#!/usr/bin/env python3
"""從 Unicode Unihan 資料庫產生 Voicecribe 用的「字 → 拼音」表。

用法：
    python3 scripts/pinyin/build_pinyin.py <Unihan_Readings.txt> src/Voicecribe.Core/Text/pinyin.txt

Unihan_Readings.txt 在 https://www.unicode.org/Public/UCD/latest/ucd/Unihan.zip 裡。

每個字的讀音取 kMandarin（最通用的讀音）加上 kHanyuPinlu（語料庫裡實際出現過的讀音）。
只收常見讀音是刻意的：破音字的罕見讀音收得越多，字典比對時誤判成同音的機會越高。

輸出格式：一行一個字，「字<TAB>讀音 讀音 …」，讀音是不帶聲調符號的拼音加聲調數字（輕聲是 5），
例如「行<TAB>xing2 hang2」。
"""
import re
import sys
import unicodedata

TONE_MARKS = {"̄": 1, "́": 2, "̌": 3, "̀": 4}


def numbered(syllable: str) -> str:
    """'xíng' → 'xing2'；沒有聲調符號的是輕聲 → 'de5'。ü 寫成 v。"""
    tone = 5
    letters = []
    for ch in unicodedata.normalize("NFD", syllable.lower()):
        if ch in TONE_MARKS:
            tone = TONE_MARKS[ch]
        elif ch == "̈":  # ü 的兩點
            letters[-1] = "v"
        elif ch.isascii() and ch.isalpha():
            letters.append(ch)
    return "".join(letters) + str(tone)


def main() -> None:
    source, target = sys.argv[1], sys.argv[2]
    readings: dict[int, list[str]] = {}
    version = "?"
    with open(source, encoding="utf-8") as f:
        for line in f:
            if line.startswith("#"):
                m = re.search(r"Unicode Version (\S+)", line)
                if m:
                    version = m.group(1)
                continue
            parts = line.rstrip("\n").split("\t")
            if len(parts) != 3 or parts[1] not in ("kMandarin", "kHanyuPinlu"):
                continue
            code = int(parts[0][2:], 16)
            if not 0x3400 <= code <= 0x9FFF:  # 基本區與擴充 A 區；更罕見的字用不到
                continue
            found = [numbered(re.sub(r"\(\d+\)$", "", item)) for item in parts[2].split()]
            existing = readings.get(code, [])
            # kMandarin 排在前面：第一個讀音是最通用的
            ordered = found + existing if parts[1] == "kMandarin" else existing + found
            readings[code] = list(dict.fromkeys(ordered))

    with open(target, "w", encoding="utf-8", newline="\n") as out:
        out.write(f"# Voicecribe 字 → 拼音表，由 Unicode Unihan {version} 的 kMandarin 與 kHanyuPinlu 產生，請勿手動修改。\n")
        out.write("# 產生方式：scripts/pinyin/build_pinyin.py。Unihan: https://www.unicode.org/reports/tr38/（Unicode License v3）\n")
        for code in sorted(readings):
            out.write(f"{chr(code)}\t{' '.join(readings[code])}\n")
    multi = sum(1 for r in readings.values() if len(r) > 1)
    print(f"{len(readings)} 個字，其中 {multi} 個有多個讀音 → {target}")


if __name__ == "__main__":
    main()
