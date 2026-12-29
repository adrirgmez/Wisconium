using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

record Login(string Site, string User, string Pass);

// Fills sign-in forms from the password manager. A page is only given a password after the user clicks "Rellenar".
static class Autofill
{
    // Shared by both scripts. Finds the visible sign-in fields, also inside web components; pages that ask for a new password don't count.
    const string Find = """
        const find = () => {
          const all = [], walk = root => { for (const e of root.querySelectorAll('*')) { if (e.tagName === 'INPUT') all.push(e); if (e.shadowRoot) walk(e.shadowRoot); } };
          walk(document);
          const seen = all.filter(e => !e.disabled && !e.readOnly && e.checkVisibility({ opacityProperty: true, visibilityProperty: true }) && e.getBoundingClientRect().width > 9);
          const passes = seen.filter(e => e.type === 'password');
          if (passes.length > 1 || passes.some(e => /new-password|one-time-code/.test(e.autocomplete))) return {};
          const pass = passes[0], text = e => /^(text|email|tel)$/.test(e.type);
          const user = pass ? seen.slice(0, seen.indexOf(pass)).filter(e => text(e) && e.form === pass.form).pop()
                            : seen.find(e => text(e) && /\busername\b/.test(e.autocomplete));
          return { user, pass };
        };
        """;

    // "pass", "user" (sites that ask for the name first) or "" when there is nothing to fill or Chromium already did.
    public const string Probe = "(() => { 'use strict'; " + Find + """
          const { user, pass } = find(), main = pass || user;
          return !main || main.value || main.matches(':autofill') ? '' : pass ? 'pass' : 'user';
        })()
        """;

    // The origin is checked before anything the page could have replaced runs: it may have changed since the click.
    public static string Fill(Login login, string origin) =>
        "(() => { 'use strict'; if (location.origin !== " + JsonSerializer.Serialize(origin) + ") return false; " + Find + """
          const put = (e, text) => {
            if (!e || !text) return;
            e.focus();
            Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(e, text); // sites made with React ignore e.value = …
            for (const type of ['input', 'change']) e.dispatchEvent(new Event(type, { bubbles: true, composed: true }));
          };
          const { user, pass } = find();
        """ + $"put(user, {JsonSerializer.Serialize(login.User)}); put(pass, {JsonSerializer.Serialize(login.Pass)}); return !!(user || pass); }})()";

    static string Host(Uri u) => u.IdnHost.StartsWith("www.") ? u.IdnHost[4..] : u.IdnHost;

    // The scheme, host and port of a page that may be filled in, or null. Never on plain http, where anyone on the network could read it.
    public static string Origin(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http" && u.IsLoopback) ? $"{u.Scheme}://{u.IdnHost}{(u.IsDefaultPort ? "" : ":" + u.Port)}" : null;

    // Logins saved for this site. "google.com" also works on accounts.google.com, but not the other way round.
    public static List<Login> For(string url, string vault)
    {
        var found = new List<(Login login, bool exact)>();
        if (Origin(url) == null) return new();
        var host = Host(new Uri(url));
        using var doc = JsonDocument.Parse(vault);
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            string Get(string name) => item.TryGetProperty(name, out var v) ? v.GetString() ?? "" : "";
            string saved = Get("site").Trim(), pass = Get("pass");
            if (pass == "" || !Uri.TryCreate(saved.Contains("://") ? saved : "https://" + saved, UriKind.Absolute, out var u)) continue;
            var site = Host(u);
            if (host == site || site.Contains('.') && host.EndsWith("." + site)) found.Add((new Login(site, Get("user"), pass), host == site));
        }
        return (found.Exists(f => f.exact) ? found.Where(f => f.exact) : found).Select(f => f.login).Distinct().ToList();
    }

#if DEBUG
    public static void SelfCheck()
    {
        const string vault = """
            [{"site":"google.com","user":"g","pass":"1"},{"site":"https://www.insta.com/login","user":"i","pass":"2"},{"site":"mail.uni.es","user":"m","pass":"3"},
             {"site":"com","user":"x","pass":"4"},{"site":"","user":"x","pass":"5"},{"site":"solo.com","user":"x"},{"site":"sub.google.com","user":"s","pass":"6"}]
            """;
        static void Same(string url, string users) { var got = string.Join(",", For(url, vault).Select(l => l.User)); System.Diagnostics.Trace.Assert(got == users, url + ": " + got); }
        Same("https://google.com/", "g"); Same("https://accounts.google.com/x", "g"); Same("https://sub.google.com/", "s");
        Same("https://insta.com/", "i"); Same("https://www.insta.com/a", "i"); Same("https://uni.es/", "");
        Same("https://notgoogle.com/", ""); Same("https://google.com.evil.com/", ""); Same("https://evil.com/google.com", ""); Same("https://google.com@evil.com/", "");
        Same("http://google.com/", ""); Same("https://solo.com/", ""); Same("file:///C:/a.html", "");
    }
#endif
}
