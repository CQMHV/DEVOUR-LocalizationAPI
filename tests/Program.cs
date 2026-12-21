// SPDX-License-Identifier: AGPL-3.0-only
using Devour.LocalizationAPI;
using System.Text;

int checks = 0;
void Check(bool valid, string name)
{
    if (!valid) throw new Exception(name);
    checks++;
}
void Reject<T>(Action test, string name) where T : Exception
{
    try { test(); }
    catch (T) { checks++; return; }
    throw new Exception(name);
}

string directory = Directory.CreateTempSubdirectory("DevourLocalization").FullName;
try
{
    ModLocalizer Load(string json, bool bom = false)
    {
        string file = Path.Combine(directory, "test.json");
        File.WriteAllText(file, json, new UTF8Encoding(bom));
        return ModLocalizer.Load(file);
    }

    var one = Load("""
        {"english":{"item":"Light","count":"{0} · {1}"},"chinese":{"item":"灯","count":"{1} 个{0}"}}
        """, true);
    var two = Load("""
        {"english":{"item":"Second"},"chinese":{"item":"第二个"}}
        """);
    var label = one["item"];
    var argsForCount = new object[] {label, 2};
    var summary = one.Bind("count", argsForCount);
    argsForCount[1] = 99;
    Reject<InvalidOperationException>(() => _ = label.Value, "defer resolution until language is known");
    int count = 0, errors = 0;
    void Changed(string language) { count++; Check(language == LocalizationApi.CurrentLanguage, "updated before notification"); }
    void Failing(string _) => throw new InvalidOperationException("Subscriber failure");
    LocalizationApi.Report = _ => errors++;
    LocalizationApi.LanguageChanged += Failing;
    LocalizationApi.LanguageChanged += Changed;
    LocalizationApi.Publish("");
    Check(count == 0, "ignore unavailable game language");
    LocalizationApi.Publish("english");
    Check(count == 1 && errors == 1, "subscriber error isolation");
    Check(summary.Value == "Light · 2" && two.Get("item") == "Second", "separate mod catalogs and captured arguments");
    int revision = LocalizationApi.Revision;
    LocalizationApi.Publish("ENGLISH");
    Check(LocalizationApi.Revision == revision && count == 1, "stable language");
    LocalizationApi.Publish("English", true);
    Check(LocalizationApi.Revision == revision + 1 && count == 1, "font only notification");
    LocalizationApi.LanguageChanged -= Failing;
    LocalizationApi.Publish("chinese");
    Check(summary.Value == "2 个灯" && label.Value == "灯" && two.Get("item") == "第二个", "live localized arguments");
    Check(count == 2 && errors == 1, "unsubscribe");
    Check(one.Get("count", "{0}", "x") == "x 个{0}", "literal user data");
    Reject<KeyNotFoundException>(() => one.Get("unknown"), "unknown key");
    Reject<ArgumentException>(() => one.Get("count", 1), "missing argument");
    Reject<ArgumentException>(() => one.Get("item", 1), "unexpected argument");
    Reject<ArgumentException>(() => ModLocalizer.LoadFor(typeof(ModLocalizer).Assembly, "../data.json"), "relative path");
    foreach (var invalid in new[]
    {
        "{", "[]", "{}", """{"english":{}}""", """{"chinese":{"key":"值"}}""",
        """{"english":{"a":"one","a":"two"}}""", """{"english":{"a":"one"},"ENGLISH":{"a":"two"}}""",
        """{"english":{"a":" "}}""", """{"english":{"a":1}}""", """{"english":{"a":null}}""",
        """{"english":{"":"v"}}""", """{"english":{"a":"{1}"}}""", """{"english":{"a":"{"}}""",
        """{"english":{"a":"{0,9000}"}}""", """{"english":{"a":"{0}"},"chinese":{"a":"不带参数"}}""",
        """{"english":{"a":"text"},"chinese":{"b":"另一项"}}"""
    }) Reject<InvalidDataException>(() => Load(invalid), "malformed catalog " + invalid);
    LocalizationApi.Reset();
    LocalizationApi.Publish("english");
    Check(count == 2, "unload releases handlers");
    var partial = Load("""
        {"english":{"word":"Lamp","status":"Using {0}"},"chinese":{"word":"灯"}}
        """);
    var info = partial.Bind("status", partial["word"]);
    LocalizationApi.Publish("chinese");
    Check(info.Value == "Using 灯", "per-key English fallback without replacing translated arguments");
    LocalizationApi.Publish("new-language");
    Check(info.Value == "Using Lamp" && LocalizationApi.CurrentLanguage == "new-language",
        "future game language uses this mod's English strings");
    Reject<KeyNotFoundException>(() => partial.Get("typo"), "unknown English key still fails");
    LocalizationApi.Publish("CHINESE");
    Check(info.Value == "Using 灯", "return to translated language");
}
finally
{
    File.Delete(Path.Combine(directory, "test.json"));
    Directory.Delete(directory);
}
Console.WriteLine($"PASS: {checks} localization checks");
