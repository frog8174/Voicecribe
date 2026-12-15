using System.Reflection;
using System.Text;

namespace Voicecribe.Core.Text;

/// <summary>
/// 用發音把轉錄結果裡聽錯的字典詞彙改回來，例如字典有「陳紫媛」時，把「陳子媛」改成「陳紫媛」。
/// 資料檔 pinyin.txt 由 scripts/pinyin/build_pinyin.py 從 Unicode Unihan 產生。
///
/// 規則（在 14 萬字的文章上用 370 個詞彙測試後選定，目標是寧可漏改也不要亂改）：
/// 1. 只比對和詞彙一樣長的片段，逐字比較。不一樣的字必須同音：
///    兩個字的詞彙要聲調也相同；三個字以上不看聲調，並把台灣常見的混讀視為同音
///    （ㄓㄗ、ㄔㄘ、ㄕㄙ、ㄥㄣ）。
/// 2. 片段裡至少要有一個字和詞彙相同。
/// 3. 不一樣的字如果是最常見的虛詞（的、之、為…），不改：這種片段多半是跨了詞的邊界。
///
/// 已知改不了或會改錯的情況：
/// - 文字裡本來就是另一個同音的詞（字典有「陳靜」時，「沉靜的夜晚」會被改掉）。兩個字的詞彙最容易遇到。
/// - 多讀音的姓（區、單、解…）被唸成另一個讀音時比對不到。
/// - 含英文或數字的詞彙不處理。
/// </summary>
public sealed class DictionaryCorrector
{
    private const string FunctionCharacters = "的之為於是在和與及了";
    private static readonly Lazy<DictionaryCorrector> s_default = new(LoadEmbedded);

    /// <summary>內建拼音表的修正器。第一次使用時載入，可以在背景先呼叫 <see cref="Preload"/>。</summary>
    public static DictionaryCorrector Default => s_default.Value;

    /// <summary>在背景先載入資料，避免第一次修正時延遲。</summary>
    public static void Preload() => _ = Task.Run(() => s_default.Value);

    /// <summary>字 → 讀音（拼音加聲調數字，例如 xing2）。</summary>
    private readonly Dictionary<char, string[]> _readings;

    private DictionaryCorrector(Dictionary<char, string[]> readings) => _readings = readings;

    /// <summary>讀取 pinyin.txt 格式的資料：一行「字 TAB 讀音 讀音 …」。</summary>
    public static DictionaryCorrector Parse(TextReader reader)
    {
        var readings = new Dictionary<char, string[]>();
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length < 3 || line[0] == '#' || line[1] != '\t') continue;
            readings.TryAdd(line[0], line[2..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        return new DictionaryCorrector(readings);
    }

    private static DictionaryCorrector LoadEmbedded()
    {
        var assembly = typeof(DictionaryCorrector).Assembly;
        using var stream = assembly.GetManifestResourceStream("Voicecribe.Core.Text.pinyin.txt")
            ?? throw new InvalidOperationException("找不到內建的拼音資料（pinyin.txt）。");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Parse(reader);
    }

    /// <summary>把 <paramref name="text"/> 裡和字典詞彙同音的片段換成詞彙的寫法。沒有可換的就原樣回傳。</summary>
    public string Correct(string? text, IReadOnlyList<string> terms)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";

        // 長的詞彙先處理：「歐陽懋」和「陽懋」都符合時用長的。
        var ordered = terms.Select(t => t.Trim()).Where(IsComparable).Distinct().OrderByDescending(t => t.Length);
        char[]? buffer = null;
        var taken = new bool[text.Length];
        foreach (var term in ordered)
        {
            bool strict = term.Length == 2;
            var termSounds = term.Select(c => Sounds(c, strict)).ToArray();
            for (int start = 0; start + term.Length <= text.Length; start++)
            {
                if (!Matches(text, start, term, termSounds, strict, taken)) continue;
                buffer ??= text.ToCharArray();
                term.CopyTo(0, buffer, start, term.Length);
                Array.Fill(taken, true, start, term.Length);
                start += term.Length - 1;
            }
        }
        return buffer is null ? text : new string(buffer);
    }

    /// <summary>至少兩個字，而且每個字都查得到讀音（所以含英文、數字的詞彙不處理）。</summary>
    private bool IsComparable(string term) => term.Length >= 2 && term.All(_readings.ContainsKey);

    private bool Matches(string text, int start, string term, HashSet<string>[] termSounds, bool strict, bool[] taken)
    {
        int same = 0;
        for (int k = 0; k < term.Length; k++)
        {
            char heard = text[start + k];
            if (taken[start + k]) return false;
            if (heard == term[k])
            {
                same++;
                continue;
            }
            if (FunctionCharacters.Contains(heard) || !_readings.ContainsKey(heard)) return false;
            if (!Sounds(heard, strict).Overlaps(termSounds[k])) return false;
        }
        // same == term.Length 表示本來就是正確的寫法，不用改。
        return same >= 1 && same < term.Length;
    }

    private HashSet<string> Sounds(char ch, bool strict) =>
        _readings[ch].Select(r => strict ? r : Loose(r)).ToHashSet(StringComparer.Ordinal);

    /// <summary>去掉聲調，並把台灣常見的混讀合併：zh/z、ch/c、sh/s、eng/en、ing/in。</summary>
    internal static string Loose(string reading)
    {
        var syllable = reading.TrimEnd('1', '2', '3', '4', '5');
        if (syllable.Length > 1 && syllable[1] == 'h' && syllable[0] is 'z' or 'c' or 's') syllable = syllable[0] + syllable[2..];
        if (syllable.EndsWith("eng", StringComparison.Ordinal) || syllable.EndsWith("ing", StringComparison.Ordinal))
            syllable = syllable[..^1];
        return syllable;
    }
}
