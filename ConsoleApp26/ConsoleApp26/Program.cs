using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CodeAI;

// ══════════════════════════════════════════════════════════════
//  THEME
// ══════════════════════════════════════════════════════════════
static class Theme
{
    public static readonly ConsoleColor Accent = ConsoleColor.Cyan;
    public static readonly ConsoleColor AccentAlt = ConsoleColor.Magenta;
    public static readonly ConsoleColor Success = ConsoleColor.Green;
    public static readonly ConsoleColor Warning = ConsoleColor.Yellow;
    public static readonly ConsoleColor Error = ConsoleColor.Red;
    public static readonly ConsoleColor Muted = ConsoleColor.DarkGray;
    public static readonly ConsoleColor Text = ConsoleColor.White;
    public static readonly ConsoleColor CodeKeyword = ConsoleColor.Cyan;
    public static readonly ConsoleColor CodeString = ConsoleColor.Yellow;
    public static readonly ConsoleColor CodeComment = ConsoleColor.DarkGreen;
    public static readonly ConsoleColor CodeNumber = ConsoleColor.Magenta;
    public static readonly ConsoleColor CodeDefault = ConsoleColor.White;
}

// ══════════════════════════════════════════════════════════════
//  CONSOLE HELPERS
// ══════════════════════════════════════════════════════════════
static class Con
{
    public static void Write(string text, ConsoleColor color)
    { Console.ForegroundColor = color; Console.Write(text); Console.ResetColor(); }

    public static void WriteLine(string text, ConsoleColor color)
    { Console.ForegroundColor = color; Console.WriteLine(text); Console.ResetColor(); }

    public static void WriteGradientLine(string text)
    {
        ConsoleColor[] g = [ConsoleColor.Cyan, ConsoleColor.Cyan, ConsoleColor.Blue,
                            ConsoleColor.Magenta, ConsoleColor.Magenta];
        int seg = Math.Max(1, text.Length / g.Length);
        for (int i = 0; i < text.Length; i++)
        { Console.ForegroundColor = g[Math.Min(i / seg, g.Length - 1)]; Console.Write(text[i]); }
        Console.ResetColor(); Console.WriteLine();
    }

    public static void Blank(int n = 1) { for (int i = 0; i < n; i++) Console.WriteLine(); }
    public static int W => Math.Min(Console.WindowWidth, 120);
}

// ══════════════════════════════════════════════════════════════
//  BOX DRAWING
// ══════════════════════════════════════════════════════════════
static class Box
{
    const char TL = '╔', TR = '╗', BL = '╚', BR = '╝', H = '═', V = '║', ML = '╠', MR = '╣';

    public static void Top(int w, ConsoleColor c) => Con.WriteLine(TL + new string(H, w - 2) + TR, c);
    public static void Bot(int w, ConsoleColor c) => Con.WriteLine(BL + new string(H, w - 2) + BR, c);
    public static void Sep(int w, ConsoleColor c) => Con.WriteLine(ML + new string(H, w - 2) + MR, c);

    public static void Row(string txt, int w, ConsoleColor border, ConsoleColor text)
    {
        int inner = Math.Max(0, w - 4);
        string s = txt.Length <= inner ? txt.PadRight(inner) : txt[..inner];
        Con.Write(V + " ", border);
        Con.Write(s, text);
        Con.WriteLine(" " + V, border);
    }
}

// ══════════════════════════════════════════════════════════════
//  SPINNER
// ══════════════════════════════════════════════════════════════
static class Spinner
{
    static readonly string[] F = ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"];

    public static async Task RunAsync(string msg, Task work)
    {
        var cts = new CancellationTokenSource();
        var spin = Task.Run(async () =>
        {
            try { Console.CursorVisible = false; } catch { }
            for (int i = 0; !cts.Token.IsCancellationRequested; i++)
            {
                try
                {
                    Console.SetCursorPosition(0, Console.CursorTop);
                    Con.Write($"  {F[i % F.Length]}  ", Theme.Accent);
                    Con.Write(msg, Theme.Muted);
                    Console.Write("     ");
                }
                catch { }
                await Task.Delay(80, CancellationToken.None).ConfigureAwait(false);
            }
        }, cts.Token);

        await work;
        cts.Cancel();
        try { await spin; } catch (OperationCanceledException) { }

        try
        {
            Console.SetCursorPosition(0, Console.CursorTop);
            Console.Write(new string(' ', Console.WindowWidth - 1));
            Console.SetCursorPosition(0, Console.CursorTop);
            Console.CursorVisible = true;
        }
        catch { }
    }
}

// ══════════════════════════════════════════════════════════════
//  SYNTAX HIGHLIGHTER
// ══════════════════════════════════════════════════════════════
static class SyntaxHL
{
    static readonly string[] CsKW = ["using","namespace","class","static","void","string","int","bool",
        "var","return","if","else","for","foreach","while","new","public","private","protected","async",
        "await","Task","null","true","false","readonly","const","override","virtual","abstract",
        "interface","enum","try","catch","throw","in","out","ref","this","base","params","sealed"];
    static readonly string[] PyKW = ["def","class","import","from","return","if","elif","else","for",
        "while","in","not","and","or","True","False","None","with","as","try","except","finally",
        "raise","pass","break","continue","lambda","yield","async","await","global","nonlocal","self"];
    static readonly string[] CppKW = ["int","void","bool","char","float","double","long","short","auto",
        "const","static","return","if","else","for","while","do","switch","case","break","continue",
        "new","delete","nullptr","true","false","class","struct","public","private","protected",
        "virtual","override","#include","#define","namespace","using","template","typename",
        "std","cout","cin","endl","string"];

    public static void PrintLine(string line, string lang)
    {
        string[] kw = lang.ToLower() switch
        {
            "c#" or "csharp" => CsKW,
            "python" => PyKW,
            "c++" or "cpp" => CppKW,
            _ => []
        };

        bool isComment = lang.ToLower() == "python"
            ? line.TrimStart().StartsWith('#')
            : line.TrimStart().StartsWith("//") || line.TrimStart().StartsWith("/*")
              || line.TrimStart().StartsWith('*');

        if (isComment) { Con.WriteLine(line, Theme.CodeComment); return; }

        foreach (var (tok, kind) in Tokenise(line))
        {
            Console.ForegroundColor = kind switch
            {
                TK.Str => Theme.CodeString,
                TK.Num => Theme.CodeNumber,
                TK.Word => kw.Contains(tok) ? Theme.CodeKeyword : Theme.CodeDefault,
                _ => Theme.CodeDefault
            };
            Console.Write(tok);
        }
        Console.ResetColor();
        Console.WriteLine();
    }

    enum TK { Word, Str, Num, Other }

    static List<(string, TK)> Tokenise(string line)
    {
        var res = new List<(string, TK)>();
        int i = 0;
        while (i < line.Length)
        {
            char c = line[i];
            if (c == '"' || c == '\'' || c == '`')
            {
                int j = i + 1;
                while (j < line.Length && line[j] != c) j++;
                int end = j < line.Length ? j + 1 : j;
                res.Add((line[i..end], TK.Str)); i = end; continue;
            }
            if (char.IsDigit(c))
            {
                int j = i;
                while (j < line.Length && (char.IsDigit(line[j]) || line[j] == '.' || line[j] == 'f')) j++;
                res.Add((line[i..j], TK.Num)); i = j; continue;
            }
            if (char.IsLetter(c) || c == '_' || c == '#')
            {
                int j = i + 1;  // j parte da i+1: '#' è già incluso in line[i..j]
                while (j < line.Length && (char.IsLetterOrDigit(line[j]) || line[j] == '_')) j++;
                res.Add((line[i..j], TK.Word)); i = j; continue;
            }
            res.Add((c.ToString(), TK.Other)); i++;
        }
        return res;
    }
}

// ══════════════════════════════════════════════════════════════
//  AI PROVIDER INTERFACE
// ══════════════════════════════════════════════════════════════
interface IAiProvider
{
    string Name { get; }
    string Description { get; }
    bool NeedsKey { get; }
    Task<string> GenerateCodeAsync(string prompt, string language);
}

// ──────────────────────────────────────────────────────────────
//  OLLAMA  (locale, nessuna API key)
// ──────────────────────────────────────────────────────────────
class OllamaProvider : IAiProvider
{
    readonly HttpClient _http;
    readonly string _model;

    public string Name => "Ollama (Locale)";
    public string Description => "Modelli locali — nessuna API key, gira sul tuo PC";
    public bool NeedsKey => false;

    public OllamaProvider(string model = "codellama")
    {
        _model = model;
        _http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:11434"),
            Timeout = TimeSpan.FromSeconds(180)
        };
    }

    public async Task<string> GenerateCodeAsync(string prompt, string language)
    {
        string sys = $"Sei un esperto programmatore {language}. Genera SOLO codice {language} " +
                     "pulito, funzionante e commentato in italiano. Nessun markdown, nessun backtick.";

        var body = new
        {
            model = _model,
            stream = false,
            messages = new[] {
                             new { role = "system",    content = sys },
                             new { role = "user",      content = prompt }
                         }
        };

        var req = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };

        HttpResponseMessage resp;
        try { resp = await _http.SendAsync(req); }
        catch (HttpRequestException) { throw new Exception("Ollama non raggiungibile. Avvia Ollama con: ollama serve"); }

        string raw = await resp.Content.ReadAsStringAsync();
        if (!resp.IsSuccessStatusCode) throw new Exception($"Ollama error {(int)resp.StatusCode}: {raw}");

        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement.GetProperty("message").GetProperty("content").GetString() ?? "";
    }
}

// ──────────────────────────────────────────────────────────────
//  GROQ  (API key gratuita — console.groq.com)
// ──────────────────────────────────────────────────────────────
class GroqProvider(string apiKey) : IAiProvider
{
    readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://api.groq.com"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    public string Name => "Groq (Cloud Gratuito)";
    public string Description => "API gratuita, ultra veloce — console.groq.com";
    public bool NeedsKey => true;

    // Modelli Groq gratuiti (2025)
    static readonly string[] Models = ["llama-3.3-70b-versatile", "llama3-70b-8192", "mixtral-8x7b-32768"];

    public async Task<string> GenerateCodeAsync(string prompt, string language)
    {
        string sys = $"Sei un esperto programmatore {language}. Genera SOLO codice {language} " +
                     "pulito, funzionante e commentato in italiano. Nessun markdown, nessun backtick.";

        var body = new
        {
            model = Models[0],
            messages = new[] {
                new { role = "system", content = sys },
                new { role = "user",   content = prompt }
            },
            max_tokens = 2048,
            temperature = 0.2
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "/openai/v1/chat/completions");
        req.Headers.Add("Authorization", $"Bearer {apiKey}");
        req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        var resp = await _http.SendAsync(req);
        string raw = await resp.Content.ReadAsStringAsync();
        if (!resp.IsSuccessStatusCode) throw new Exception($"Groq error {(int)resp.StatusCode}: {raw}");

        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "";
    }
}

// ──────────────────────────────────────────────────────────────
//  GEMINI  (API key gratuita — aistudio.google.com)
// ──────────────────────────────────────────────────────────────
class GeminiProvider(string apiKey) : IAiProvider
{
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };

    public string Name => "Gemini (Google Gratuito)";
    public string Description => "API gratuita di Google — aistudio.google.com";
    public bool NeedsKey => true;

    public async Task<string> GenerateCodeAsync(string prompt, string language)
    {
        string sys = $"Sei un esperto programmatore {language}. Genera SOLO codice {language} " +
                     "pulito, funzionante e commentato in italiano. Nessun markdown, nessun backtick.";

        var body = new
        {
            system_instruction = new { parts = new[] { new { text = sys } } },
            contents = new[] {
                new { role = "user", parts = new[] { new { text = prompt } } }
            },
            generationConfig = new { maxOutputTokens = 2048, temperature = 0.2 }
        };

        string url = $"https://generativelanguage.googleapis.com/v1beta/models/" +
                     $"gemini-2.0-flash:generateContent?key={apiKey}";

        var req = new HttpRequestMessage(HttpMethod.Post, url)
        { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };

        var resp = await _http.SendAsync(req);
        string raw = await resp.Content.ReadAsStringAsync();
        if (!resp.IsSuccessStatusCode) throw new Exception($"Gemini error {(int)resp.StatusCode}: {raw}");

        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? "";
    }
}

// ══════════════════════════════════════════════════════════════
//  HISTORY
// ══════════════════════════════════════════════════════════════
class History
{
    public record Entry(string Provider, string Language, string Prompt, string Code, DateTime At);
    readonly List<Entry> _list = [];

    public void Add(string prov, string lang, string prompt, string code)
        => _list.Add(new(prov, lang, prompt, code, DateTime.Now));

    public IReadOnlyList<Entry> All => _list;

    public Entry? Last => _list.Count > 0 ? _list[^1] : null;

    public void Show()
    {
        if (_list.Count == 0) { Con.WriteLine("  Nessun codice generato.", Theme.Muted); return; }
        int w = Con.W;
        for (int i = 0; i < _list.Count; i++)
        {
            var e = _list[i];
            Box.Top(w, Theme.Muted);
            Box.Row($"#{i + 1}  [{e.Language} via {e.Provider}]  {e.At:HH:mm:ss}  —  {e.Prompt}", w, Theme.Muted, Theme.Warning);
            Box.Bot(w, Theme.Muted);
        }
    }
}

// ══════════════════════════════════════════════════════════════
//  APPLICATION
// ══════════════════════════════════════════════════════════════
class App
{
    IAiProvider _provider;
    readonly History _history = new();
    string _lang = "Python";

    static readonly string[] Langs = ["Python", "C#", "C++"];

    public App(IAiProvider provider) => _provider = provider;

    // ── BANNER ─────────────────────────────────────────────────
    static void DrawBanner()
    {
        Con.Blank();
        string[] art = [
            @"  ██████╗ ██████╗ ██████╗ ███████╗       █████╗ ██╗",
            @" ██╔════╝██╔═══██╗██╔══██╗██╔════╝      ██╔══██╗██║",
            @" ██║     ██║   ██║██║  ██║█████╗        ███████║██║",
            @" ██║     ██║   ██║██║  ██║██╔══╝        ██╔══██║██║",
            @" ╚██████╗╚██████╔╝██████╔╝███████╗      ██║  ██║██║",
            @"  ╚═════╝ ╚═════╝ ╚═════╝ ╚══════╝      ╚═╝  ╚═╝╚═╝",
        ];
        foreach (var l in art) Con.WriteGradientLine(l);
        Con.Blank();
        string sub = "  ✦  Generatore di Codice  —  Python · C# · C++  ✦";
        int pad = Math.Max(sub.Length, (Con.W + sub.Length) / 2);
        Con.WriteLine(sub.PadLeft(pad), Theme.Muted);
        Con.Blank();
    }

    // ── STATUS BAR ─────────────────────────────────────────────
    void DrawStatus()
    {
        int w = Con.W;
        string left = $" ⚙  {_provider.Name}  │  {_lang}";
        string right = $"Sessione: {_history.All.Count} snippet  ";
        int mid = Math.Max(0, w - left.Length - right.Length - 2);
        Console.ForegroundColor = Theme.Muted;
        Console.WriteLine(left + new string('─', mid) + right);
        Console.ResetColor();
    }

    // ── MAIN MENU ──────────────────────────────────────────────
    void DrawMenu()
    {
        int w = Con.W;
        Con.Blank();
        Box.Top(w, Theme.Accent);
        Box.Row("  MENU", w, Theme.Accent, Theme.Accent);
        Box.Sep(w, Theme.Accent);
        Box.Row("  [1]  Genera codice           —  descrivi cosa vuoi creare", w, Theme.Accent, Theme.Text);
        Box.Row("  [2]  Cambia linguaggio        —  Python / C# / C++", w, Theme.Accent, Theme.Text);
        Box.Row("  [3]  Cambia provider AI       —  Ollama / Groq / Gemini", w, Theme.Accent, Theme.Text);
        Box.Row("  [4]  Cronologia sessione      —  rivedi gli snippet", w, Theme.Accent, Theme.Text);
        Box.Row("  [5]  Salva ultimo snippet     —  esporta su file", w, Theme.Accent, Theme.Text);
        Box.Row("  [0]  Esci", w, Theme.Accent, Theme.Text);
        Box.Bot(w, Theme.Accent);
    }

    // ── SELEZIONE LINGUAGGIO ───────────────────────────────────
    void SelectLang()
    {
        int w = Con.W; Con.Blank();
        Box.Top(w, Theme.AccentAlt);
        Box.Row("  SELEZIONA LINGUAGGIO", w, Theme.AccentAlt, Theme.AccentAlt);
        Box.Sep(w, Theme.AccentAlt);
        Box.Row("  [1]  🐍  Python", w, Theme.AccentAlt, Theme.Text);
        Box.Row("  [2]  💙  C#", w, Theme.AccentAlt, Theme.Text);
        Box.Row("  [3]  ⚡  C++", w, Theme.AccentAlt, Theme.Text);
        Box.Bot(w, Theme.AccentAlt);
        Con.Blank(); Con.Write("  ❯ Scelta: ", Theme.AccentAlt);
        string? c = Console.ReadLine()?.Trim();
        if (c is "1" or "2" or "3")
        { _lang = Langs[int.Parse(c) - 1]; Con.WriteLine($"\n  ✔  {_lang}", Theme.Success); }
        else Con.WriteLine("\n  ✘  Scelta non valida.", Theme.Warning);
    }

    // ── SELEZIONE PROVIDER ─────────────────────────────────────
    async Task SelectProvider()
    {
        int w = Con.W; Con.Blank();
        Box.Top(w, Theme.AccentAlt);
        Box.Row("  SELEZIONA PROVIDER AI", w, Theme.AccentAlt, Theme.AccentAlt);
        Box.Sep(w, Theme.AccentAlt);
        Box.Row("  [1]  🖥️   Ollama (Locale)      —  GRATUITO, nessuna key, serve Ollama installato", w, Theme.AccentAlt, Theme.Text);
        Box.Row("  [2]  ⚡  Groq                  —  GRATUITO, key da console.groq.com", w, Theme.AccentAlt, Theme.Text);
        Box.Row("  [3]  🌐  Gemini (Google)       —  GRATUITO, key da aistudio.google.com", w, Theme.AccentAlt, Theme.Text);
        Box.Bot(w, Theme.AccentAlt);
        Con.Blank(); Con.Write("  ❯ Scelta: ", Theme.AccentAlt);
        string? c = Console.ReadLine()?.Trim();

        _provider = c switch
        {
            "1" => await SetupOllama(),
            "2" => await SetupKeyProvider("Groq", "console.groq.com", key => new GroqProvider(key)),
            "3" => await SetupKeyProvider("Gemini", "aistudio.google.com", key => new GeminiProvider(key)),
            _ => _provider
        };
        Con.WriteLine($"\n  ✔  Provider impostato: {_provider.Name}", Theme.Success);
    }

    static async Task<IAiProvider> SetupOllama()
    {
        int w = Con.W; Con.Blank();
        Box.Top(w, Theme.Success);
        Box.Row("  OLLAMA — CONFIGURAZIONE", w, Theme.Success, Theme.Success);
        Box.Sep(w, Theme.Success);
        Box.Row("  Modelli consigliati per la generazione di codice:", w, Theme.Success, Theme.Muted);
        Box.Row("  [1]  codellama        —  Meta, ottimo per codice (3.8 GB)", w, Theme.Success, Theme.Text);
        Box.Row("  [2]  deepseek-coder   —  Specializzato, molto preciso  (776 MB)", w, Theme.Success, Theme.Text);
        Box.Row("  [3]  qwen2.5-coder    —  Alibaba, moderno (4.7 GB)", w, Theme.Success, Theme.Text);
        Box.Row("  [4]  tinyllama        —  Piccolo e veloce, 600 MB — per PC lenti", w, Theme.Success, Theme.Text);
        Box.Row("  [5]  Inserisci manualmente...", w, Theme.Success, Theme.Muted);
        Box.Bot(w, Theme.Success);

        Con.Blank(); Con.Write("  ❯ Scelta: ", Theme.Success);
        string? c = Console.ReadLine()?.Trim();
        string model = c switch
        {
            "1" => "codellama",
            "2" => "deepseek-coder",
            "3" => "qwen2.5-coder",
            "4" => "tinyllama",
            _ => AskModelName()
        };

        Con.Blank();
        Con.WriteLine($"  Modello selezionato: {model}", Theme.Accent);
        Con.Blank();

        // Verifica che Ollama sia in esecuzione
        var prov = new OllamaProvider(model);
        Con.Write("  Verifico connessione a Ollama... ", Theme.Muted);
        bool online = await CheckOllamaAsync();
        if (online)
            Con.WriteLine("✔ online", Theme.Success);
        else
        {
            Con.WriteLine("✘ non raggiungibile", Theme.Error);
            Con.Blank();
            Con.WriteLine("  Per installare Ollama visita: https://ollama.com", Theme.Muted);
            Con.WriteLine($"  Poi scarica il modello con:   ollama pull {model}", Theme.Muted);
            Con.WriteLine("  Infine avvia il server con:   ollama serve", Theme.Muted);
        }
        return prov;
    }

    static string AskModelName()
    {
        Con.Blank(); Con.Write("  ❯ Nome modello: ", Theme.Accent);
        return Console.ReadLine()?.Trim() ?? "codellama";
    }

    static async Task<bool> CheckOllamaAsync()
    {
        try
        {
            using var h = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var r = await h.GetAsync("http://localhost:11434/");
            return r.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    static async Task<IAiProvider> SetupKeyProvider(string name, string site,
                                                     Func<string, IAiProvider> factory)
    {
        int w = Con.W; Con.Blank();
        Box.Top(w, Theme.Success);
        Box.Row($"  {name.ToUpper()} — CONFIGURAZIONE", w, Theme.Success, Theme.Success);
        Box.Sep(w, Theme.Success);
        Box.Row($"  1. Vai su https://{site}", w, Theme.Success, Theme.Text);
        Box.Row("  2. Registrati (è gratis)", w, Theme.Success, Theme.Text);
        Box.Row("  3. Crea una API Key", w, Theme.Success, Theme.Text);
        Box.Row("  4. Incollala qui sotto", w, Theme.Success, Theme.Text);
        Box.Bot(w, Theme.Success);
        Con.Blank(); Con.Write("  ❯ API Key: ", Theme.Success);

        var sb = new StringBuilder();
        ConsoleKeyInfo k;
        do
        {
            k = Console.ReadKey(intercept: true);
            if (k.Key == ConsoleKey.Backspace && sb.Length > 0) { sb.Remove(sb.Length - 1, 1); Console.Write("\b \b"); }
            else if (k.Key != ConsoleKey.Enter && k.KeyChar != '\0') { sb.Append(k.KeyChar); Console.Write('*'); }
        } while (k.Key != ConsoleKey.Enter);

        Console.WriteLine();
        string key = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(key)) { Con.WriteLine("  ✘  Nessuna key inserita.", Theme.Error); return factory(""); }
        await Task.CompletedTask;
        return factory(key);
    }

    // ── GENERAZIONE CODICE ──────────────────────────────────────
    async Task GenerateCode()
    {
        int w = Con.W; Con.Blank();
        Box.Top(w, Theme.Success);
        Box.Row($"  GENERA  [{_lang}]  via  {_provider.Name}", w, Theme.Success, Theme.Success);
        Box.Bot(w, Theme.Success);
        Con.Blank(); Con.Write("  ❯ Descrivi cosa vuoi creare: ", Theme.Success);
        string? prompt = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(prompt)) { Con.WriteLine("  ✘  Descrizione vuota.", Theme.Warning); return; }

        string code = string.Empty;
        Exception? err = null;

        await Spinner.RunAsync($"Generando codice {_lang} con {_provider.Name}...", Task.Run(async () =>
        {
            try { code = await _provider.GenerateCodeAsync(prompt, _lang); }
            catch (Exception ex) { err = ex; }
        }));

        if (err != null) { Con.WriteLine($"\n  ✘  Errore: {err.Message}", Theme.Error); return; }

        // Rimuovi eventuali backtick/markdown che il modello potrebbe aver incluso
        code = StripMarkdown(code);

        _history.Add(_provider.Name, _lang, prompt, code);
        ShowCode(code, _lang, prompt);
    }

    // Rimuove ```python ... ``` o ``` ... ``` dai modelli che ignorano le istruzioni
    static string StripMarkdown(string code)
    {
        code = code.Trim();
        if (!code.StartsWith("```")) return code;
        int firstNl = code.IndexOf('\n');
        if (firstNl < 0) return code;
        code = code[(firstNl + 1)..];
        if (code.EndsWith("```")) code = code[..^3];
        return code.Trim();
    }

    // ── VISUALIZZA CODICE ──────────────────────────────────────
    static void ShowCode(string code, string lang, string prompt)
    {
        int w = Con.W; Con.Blank();
        Box.Top(w, Theme.AccentAlt);
        Box.Row($"  📄  {lang}  —  {prompt}", w, Theme.AccentAlt, Theme.Warning);
        Box.Sep(w, Theme.AccentAlt);

        string[] lines = code.Split('\n');
        int nw = lines.Length.ToString().Length;
        foreach (var (line, idx) in lines.Select((l, i) => (l, i + 1)))
        {
            Console.ForegroundColor = Theme.Muted;
            Console.Write($" {idx.ToString().PadLeft(nw)} │ ");
            Console.ResetColor();
            SyntaxHL.PrintLine(line.TrimEnd(), lang);
        }

        Box.Bot(w, Theme.AccentAlt);
        Con.Blank();
        Con.WriteLine($"  ✔  {lines.Length} righe generate!", Theme.Success);
    }

    // ── CRONOLOGIA ────────────────────────────────────────────
    void ShowHistory() { Con.Blank(); _history.Show(); }

    // ── SALVA ────────────────────────────────────────────────
    void SaveLast()
    {
        var last = _history.Last;
        if (last is null) { Con.WriteLine("\n  ✘  Nessun snippet da salvare.", Theme.Warning); return; }
        string ext = last.Language switch { "Python" => "py", "C#" => "cs", "C++" => "cpp", _ => "txt" };
        string fname = $"snippet_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}";
        try { File.WriteAllText(fname, last.Code, Encoding.UTF8); Con.WriteLine($"\n  ✔  Salvato: {fname}", Theme.Success); }
        catch (Exception ex) { Con.WriteLine($"\n  ✘  {ex.Message}", Theme.Error); }
    }

    // ── LOOP ──────────────────────────────────────────────────
    public async Task RunAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        try { Console.Title = "CodeAI — Generatore di Codice"; } catch { }

        while (true)
        {
            Console.Clear();
            DrawBanner();
            DrawStatus();
            DrawMenu();
            Con.Blank(); Con.Write("  ❯ Scelta: ", Theme.Accent);
            string? input = Console.ReadLine()?.Trim();

            switch (input)
            {
                case "1": await GenerateCode(); Pause(); break;
                case "2": SelectLang(); Pause(); break;
                case "3": await SelectProvider(); Pause(); break;
                case "4": ShowHistory(); Pause(); break;
                case "5": SaveLast(); Pause(); break;
                case "0":
                    Con.Blank(); Con.WriteLine("  Arrivederci! 👋", Theme.AccentAlt); Con.Blank(); return;
                default:
                    Con.WriteLine("  ✘  Opzione non valida.", Theme.Warning); Pause(); break;
            }
        }
    }

    static void Pause() { Con.Blank(); Con.Write("  Premi INVIO per continuare...", Theme.Muted); Console.ReadLine(); }
}

// ══════════════════════════════════════════════════════════════
//  ENTRY POINT  —  Wizard di selezione provider al primo avvio
// ══════════════════════════════════════════════════════════════
class Program
{
    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Clear();

        Con.WriteGradientLine("  ╔════════════════════════════════════════════════════════╗");
        Con.WriteGradientLine("  ║          CODE AI  —  Selezione Provider               ║");
        Con.WriteGradientLine("  ╚════════════════════════════════════════════════════════╝");
        Con.Blank();

        int w = Math.Min(Console.WindowWidth, 120);
        Box.Top(w, Theme.Muted);
        Box.Row("  Scegli il tuo provider AI (tutti gratuiti):", w, Theme.Muted, Theme.Accent);
        Box.Sep(w, Theme.Muted);
        Box.Row("  [1]  🖥️   Ollama (Locale)    — ZERO costi, ZERO key. Richiede Ollama installato.", w, Theme.Muted, Theme.Text);
        Box.Row("        Installa: https://ollama.com  →  ollama pull codellama", w, Theme.Muted, Theme.Muted);
        Box.Sep(w, Theme.Muted);
        Box.Row("  [2]  ⚡  Groq               — Gratis, velocissimo. Key da console.groq.com", w, Theme.Muted, Theme.Text);
        Box.Row("        Modelli: Llama 3.3 70B, Mixtral 8x7B", w, Theme.Muted, Theme.Muted);
        Box.Sep(w, Theme.Muted);
        Box.Row("  [3]  🌐  Gemini (Google)    — Gratis. Key da aistudio.google.com", w, Theme.Muted, Theme.Text);
        Box.Row("        Modelli: Gemini 2.0 Flash", w, Theme.Muted, Theme.Muted);
        Box.Bot(w, Theme.Muted);

        Con.Blank(); Con.Write("  ❯ Scelta [1-3]: ", Theme.Accent);
        string? choice = Console.ReadLine()?.Trim();

        IAiProvider provider = choice switch
        {
            "2" => await SetupKeyProviderStatic("Groq", "console.groq.com", k => new GroqProvider(k)),
            "3" => await SetupKeyProviderStatic("Gemini", "aistudio.google.com", k => new GeminiProvider(k)),
            _ => await SetupOllamaStatic()
        };

        Con.Blank();
        Con.WriteLine($"  ✔  Provider pronto: {provider.Name}", Theme.Success);
        await Task.Delay(800);

        var app = new App(provider);
        await app.RunAsync();
    }

    static async Task<IAiProvider> SetupOllamaStatic()
    {
        Con.Blank();
        Con.WriteLine("  Modelli disponibili per il codice:", Theme.Muted);
        Con.WriteLine("    [1] codellama      (3.8 GB)  — consigliato", Theme.Text);
        Con.WriteLine("    [2] deepseek-coder (776 MB)  — leggero e preciso", Theme.Text);
        Con.WriteLine("    [3] qwen2.5-coder  (4.7 GB)  — molto capace", Theme.Text);
        Con.WriteLine("    [4] tinyllama      (600 MB)  — PC lenti / test rapido", Theme.Text);
        Con.Blank();
        Con.Write("  ❯ Scelta [1-4] oppure nome personalizzato: ", Theme.Accent);
        string? c = Console.ReadLine()?.Trim();
        string model = c switch
        {
            "1" => "codellama",
            "2" => "deepseek-coder",
            "3" => "qwen2.5-coder",
            "4" => "tinyllama",
            _ when !string.IsNullOrWhiteSpace(c) => c,
            _ => "codellama"
        };

        Con.Blank(); Con.Write($"  Verifico Ollama ({model})... ", Theme.Muted);
        bool ok = await CheckOllama();
        Con.WriteLine(ok ? "✔ online" : "✘ offline (avvia con: ollama serve)", ok ? Theme.Success : Theme.Warning);
        return new OllamaProvider(model);
    }

    static async Task<IAiProvider> SetupKeyProviderStatic(string name, string site,
                                                           Func<string, IAiProvider> factory)
    {
        Con.Blank();
        Con.WriteLine($"  🔑  Ottieni la key gratuita su: https://{site}", Theme.Muted);
        Con.Blank();
        Con.Write($"  ❯ {name} API Key: ", Theme.Accent);

        var sb = new StringBuilder();
        ConsoleKeyInfo k;
        do
        {
            k = Console.ReadKey(intercept: true);
            if (k.Key == ConsoleKey.Backspace && sb.Length > 0) { sb.Remove(sb.Length - 1, 1); Console.Write("\b \b"); }
            else if (k.Key != ConsoleKey.Enter && k.KeyChar != '\0') { sb.Append(k.KeyChar); Console.Write('*'); }
        } while (k.Key != ConsoleKey.Enter);

        Console.WriteLine();
        string key = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(key)) Con.WriteLine("  ⚠  Key vuota. Potrai cambiarla dal menu.", Theme.Warning);
        await Task.CompletedTask;
        return factory(key);
    }

    static async Task<bool> CheckOllama()
    {
        try
        {
            using var h = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            return (await h.GetAsync("http://localhost:11434/")).IsSuccessStatusCode;
        }
        catch { return false; }
    }
}