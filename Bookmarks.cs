using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

// A page, or a folder when it has Items.
class Bookmark
{
    public string Name { get; set; } = "";
    public string Url { get; set; }
    public List<Bookmark> Items { get; set; }
}

// The bookmarks bar (bookmarks.json) and the ways to bring one from another browser.
class Bookmarks
{
    class Saved { public bool Show { get; set; } = true; public List<Bookmark> Items { get; set; } = new(); }

    readonly string file;
    readonly Saved saved = new();
    public event Action Changed;

    public Bookmarks(string file)
    {
        this.file = file;
        try { if (File.Exists(file)) saved = JsonSerializer.Deserialize<Saved>(File.ReadAllText(file)) ?? new(); }
        catch (JsonException) { try { File.Move(file, file + ".bad", true); } catch (Exception) { } } // kept aside, so the next save doesn't wipe it
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public List<Bookmark> Items => saved.Items;
    public bool Show { get => saved.Show; set { saved.Show = value; Save(); } }

    public static IEnumerable<Bookmark> Pages(IEnumerable<Bookmark> items) => items.SelectMany(b => b.Items == null ? new[] { b } : Pages(b.Items));
    public bool Has(string url) => Pages(Items).Any(b => b.Url == url);

    public void Add(string name, string url) { Items.Add(new Bookmark { Name = name, Url = url }); Save(); }
    public void Remove(Predicate<Bookmark> which) { Remove(Items, which); Save(); }
    static void Remove(List<Bookmark> items, Predicate<Bookmark> which)
    {
        items.RemoveAll(which);
        foreach (var b in items) if (b.Items != null) Remove(b.Items, which);
    }

    // Adds what isn't there yet, so importing twice repeats nothing. Returns how many pages are new.
    public int Import(List<Bookmark> items)
    {
        int before = Pages(Items).Count();
        Merge(Items, items);
        Save();
        return Pages(Items).Count() - before;
    }

    static void Merge(List<Bookmark> into, List<Bookmark> from)
    {
        foreach (var b in from)
            if (b.Items == null) { if (!into.Exists(x => x.Url == b.Url)) into.Add(b); }
            else if (into.Find(x => x.Items != null && x.Name == b.Name) is Bookmark same) Merge(same.Items, b.Items);
            else into.Add(b);
    }

    void Save()
    {
        Changed?.Invoke();
        var tmp = file + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(saved));
        File.Move(tmp, file, true);
    }

    // ---- Import -------------------------------------------------------------------------------------------------

    // Every profile of the installed browsers that has something in its bar.
    public static List<(string name, List<Bookmark> items)> OtherBrowsers()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var found = new List<(string, List<Bookmark>)>();
        foreach (var (name, folder) in new[]
        {
            ("Chrome", Path.Combine(local, @"Google\Chrome\User Data")), ("Edge", Path.Combine(local, @"Microsoft\Edge\User Data")),
            ("Brave", Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data")), ("Vivaldi", Path.Combine(local, @"Vivaldi\User Data")),
            ("Opera", Path.Combine(roaming, @"Opera Software\Opera Stable")), ("Opera GX", Path.Combine(roaming, @"Opera Software\Opera GX Stable")),
        })
            try
            {
                if (!Directory.Exists(folder)) continue;
                foreach (var dir in Directory.GetDirectories(folder).Prepend(folder)) // old versions of Opera have no profile folders
                {
                    var path = Path.Combine(dir, "Bookmarks");
                    if (!File.Exists(path)) continue;
                    var items = FromChromium(File.ReadAllText(path));
                    var profile = Path.GetFileName(dir);
                    if (items.Count > 0) found.Add((dir == folder || profile == "Default" ? name : $"{name} ({profile})", items));
                }
            }
            catch (Exception) { } // one unreadable browser must not hide the others
        return found;
    }

    // The "Bookmarks" file of Chrome and the browsers based on it: only the bar.
    public static List<Bookmark> FromChromium(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return Children(doc.RootElement.GetProperty("roots").GetProperty("bookmark_bar"));

        static List<Bookmark> Children(JsonElement folder)
        {
            var list = new List<Bookmark>();
            if (!folder.TryGetProperty("children", out var children)) return list;
            foreach (var c in children.EnumerateArray())
            {
                var name = c.GetProperty("name").GetString();
                if (c.GetProperty("type").GetString() == "folder") Keep(list, new Bookmark { Name = name, Items = Children(c) });
                else if (c.TryGetProperty("url", out var url)) Keep(list, new Bookmark { Name = name, Url = url.GetString() });
            }
            return list;
        }
    }

    // The .html every browser exports. Only its bar when the file says which folder that is, otherwise everything.
    public static List<Bookmark> FromHtml(string html)
    {
        var root = new Bookmark { Items = new() };
        Bookmark next = null, bar = null;
        var open = new Stack<Bookmark>();
        foreach (Match m in Regex.Matches(html, @"<h3\b(?<attr>[^>]*)>(?<name>.*?)</h3>|<a\b[^>]*?\bhref=""(?<url>[^""]*)""[^>]*>(?<name>.*?)</a>|(?<open><dl\b)|(?<close></dl)", RegexOptions.IgnoreCase | RegexOptions.Singleline))
        {
            var name = WebUtility.HtmlDecode(m.Groups["name"].Value);
            if (m.Groups["open"].Success) { open.Push(next ?? root); next = null; }
            else if (m.Groups["close"].Success) { if (open.Count > 0) open.Pop(); }
            else
            {
                var into = open.Count > 0 ? open.Peek() : root;
                if (m.Groups["url"].Success) { Keep(into.Items, new Bookmark { Name = name, Url = WebUtility.HtmlDecode(m.Groups["url"].Value) }); continue; }
                next = new Bookmark { Name = name, Items = new() };
                into.Items.Add(next);
                if (m.Groups["attr"].Value.Contains("PERSONAL_TOOLBAR_FOLDER", StringComparison.OrdinalIgnoreCase)) bar = next;
            }
        }
        var items = (bar ?? root).Items;
        Prune(items);
        return items;

        static void Prune(List<Bookmark> list) { foreach (var b in list) if (b.Items != null) Prune(b.Items); list.RemoveAll(b => b.Items?.Count == 0); }
    }

    // Web pages only: no javascript: bookmarks, internal pages (chrome://…) or empty folders.
    static void Keep(List<Bookmark> list, Bookmark b)
    {
        if (b.Items?.Count > 0 || (Uri.TryCreate(b.Url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https")) list.Add(b);
    }

#if DEBUG
    public static void SelfCheck()
    {
        static string Show(List<Bookmark> l) => string.Join(",", l.Select(b => b.Items == null ? b.Name + "=" + b.Url : b.Name + "[" + Show(b.Items) + "]"));
        static void Same(string got, string want) => System.Diagnostics.Trace.Assert(got == want, got);

        var chrome = FromChromium("""
            {"roots":{"bookmark_bar":{"children":[{"type":"url","name":"A","url":"https://a.com/"},{"type":"url","name":"JS","url":"javascript:alert(1)"},{"type":"folder","name":"Vacia","children":[]},
            {"type":"folder","name":"F","children":[{"type":"url","name":"B","url":"https://b.com/"}]}]},
            "other":{"children":[{"type":"url","name":"C","url":"https://c.com/"}]}}}
            """);
        Same(Show(chrome), "A=https://a.com/,F[B=https://b.com/]");

        const string html = """
            <DL><p><DT><H3 ADD_DATE="1" PERSONAL_TOOLBAR_FOLDER="true">Barra</H3><DL><p><DT><A HREF="https://a.com/?x=1&amp;y=2" ADD_DATE="1">Uno &amp; dos</A>
            <DT><H3>F</H3><DL><p><DT><A HREF="https://b.com/">B</A></DL><p><DT><A HREF="javascript:1">no</A></DL><p><DT><A HREF="https://fuera.com/">Fuera</A></DL>
            """;
        Same(Show(FromHtml(html)), "Uno & dos=https://a.com/?x=1&y=2,F[B=https://b.com/]");
        Same(Show(FromHtml(html.Replace("PERSONAL_TOOLBAR_FOLDER", "X"))), "Barra[Uno & dos=https://a.com/?x=1&y=2,F[B=https://b.com/]],Fuera=https://fuera.com/");

        var file = Path.GetTempFileName();
        File.Delete(file);
        var marks = new Bookmarks(file);
        Same(marks.Import(chrome) + "," + marks.Import(FromHtml(html)) + "," + marks.Import(FromHtml(html)), "2,1,0"); // B was already in F; twice adds nothing
        marks.Remove(b => b.Url == "https://b.com/");
        Same(Show(new Bookmarks(file).Items), Show(marks.Items)); // what was saved is what is read
        System.Diagnostics.Trace.Assert(!marks.Has("https://b.com/") && marks.Has("https://a.com/"));
        File.WriteAllText(file, "{roto");
        System.Diagnostics.Trace.Assert(new Bookmarks(file).Items.Count == 0 && File.Exists(file + ".bad"));
        File.Delete(file + ".bad");
    }
#endif
}
