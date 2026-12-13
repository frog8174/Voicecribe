# 研究：有沒有現成的 STT benchmark 可以用

狀態：資料蒐集（2026-12-13）。只查了公開資料，沒有下載或跑過任何資料集。
數字多半來自模型作者自己的模型卡，不是中立的評測。

## 結論

沒有現成的 benchmark 同時涵蓋 Voicecribe 的情境（台灣中文、中英夾雜、近距離口述、
辦公室背景人聲），也沒有中立的台灣中文排行榜。但台灣的模型作者們反覆使用同一組公開測試集，
可以直接拿來用；缺的只有「背景人聲」這一塊，要自己做。

另外，這些台灣中文的比較裡**都沒有 Cohere Transcribe**，而它正是這個專案預設的模型。
補上這個比較本身就是有用的貢獻。

## 可以直接用的公開測試集

台灣中文的模型卡常用的幾組：

| 測試集 | 內容 | 規模 | 對應的情境 | 來源 |
|---|---|---|---|---|
| Common Voice 19 zh-TW | 朗讀句子，台灣口音 | 5,013 句 | 台灣中文的基本準確度 | [Qwen3-ASR-zh-TW 模型卡][maxkuo] |
| NTUML2021 | 台大課程錄音，中文夾英文術語 | 2,000 句 | 中英夾雜、專有名詞 | [Qwen3-ASR-zh-TW 模型卡][maxkuo] |
| IVOD | 立法院質詢 | 未查到 | 正式場合、多人 | [Qwen3-ASR-zh-TW 模型卡][maxkuo] |
| ASCEND | 自然對話，中英夾雜（香港） | 10.62 小時 | 中英夾雜 | [ASCEND 論文][ascend] |
| CSZS-zh-en | 中英夾雜 | 未查到 | 中英夾雜 | [Breeze-ASR-25][breeze25] |
| Formosa 系列 | 台灣中文多種場景 | 未查到 | 台灣中文 | [Breeze-ASR-25][breeze25] |

其他中英夾雜的資料集：CS-Dialogue（104 小時，2025）是公開的；SEAME 和 DOTA-ME-CS 要付費。
（[來源][csdialogue]）

## 找不到現成的：背景人聲

沒有找到「中文、近距離口述、旁邊有人說話」的測試集。最接近的都不合用：

- **AISHELL-4、AliMeeting**：中文會議，但是遠距離收音、多人輪流發言，和口述不同。
  （[AISHELL-4][aishell4]）
- **Speech Robust Bench**：114 種干擾情境，但只有英文和西班牙文。（[來源][srb]）
- **RW-Voice-EQ Bench**：有背景人聲的類別，但看起來以英文為主。（[來源][rwvoice]）

這一塊要自己做，做法是把乾淨的口述錄音和另一段人聲依不同的音量比混在一起。
乾淨的錄音可以用上面的 Common Voice zh-TW，所以不需要另外錄音就能開始。

## 現成的評測工具

| 工具 | 能做什麼 | 限制 |
|---|---|---|
| [SpeechColab Leaderboard][speechcolab] | 指令列，指定模型和資料集就能跑 | 論文裡的評測是英文；中文測試集的現況未查證 |
| [Open ASR Leaderboard][openasr] | Hugging Face 官方排行榜的程式 | 文字正規化是英文的；多語言部分不含中文 |
| jiwer | 計算錯誤率的函式庫 | 只算分數，其他要自己寫 |

都沒有查到「對 OpenAI 相容端點跑評測」的現成做法，而這正是 Voicecribe 的串接方式。

## 順帶發現：台灣專用的模型

之前的模型清單漏了這幾個：

| 模型 | 說明 | Common Voice 19 zh-TW |
|---|---|---|
| [Breeze-ASR-25][breeze25]（聯發科） | Whisper-large-v2 微調，針對台灣中文和中英夾雜 | 7.09 |
| [Qwen3-ASR-1.7B-zh-TW][maxkuo]（社群） | Qwen3-ASR 微調，另有 0.6B 和 4-bit 版本 | 3.15 |
| TEA-ASR-1.1 | 台灣中文模型，在中國大陸口音和會議上比基礎模型差 | 3.65 |

數字愈低愈好，都出自 Qwen3-ASR-zh-TW 的模型卡，是作者自己的評測。Breeze-ASR-25 在別的來源是
8.03，表示結果會隨設定而變。Breeze-ASR-26 是台語模型，不是中文。

這代表「為台灣中文微調」已經有人做了，而且公開了模型。自己微調之前，應該先量這幾個現成的。

## 建議整理的內容

用現有的零件組成一套自己的評測，分四個部分：

1. **台灣中文基本準確度**：Common Voice 19 zh-TW
2. **中英夾雜與術語**：NTUML2021，加上 ASCEND
3. **背景人聲**：Common Voice zh-TW 混入另一段人聲，分幾種音量比
4. **真實口述**：自己錄的 30 到 50 句，不公開，只用來確認前三項的結論在實際使用時成立

所有模型用同一套文字正規化（繁簡統一、標點、全形半形）和同一套設定，
這是現有模型卡之間無法互相比較的主要原因。

評測工具對 OpenAI 相容的端點跑，這樣同一個工具就能測任何用 vLLM 架起來的模型，
也和 App 實際的使用方式一致。

## 還沒確認的

- 各測試集的授權，尤其是 NTUML2021 和 IVOD 能不能重新散布
- IVOD、CSZS-zh-en、Formosa 系列的規模和取得方式
- 哪些候選模型能用 vLLM 的轉錄端點架起來
- Common Voice 是朗讀的句子，和自然的口述有差距

[maxkuo]: https://huggingface.co/Maxkuo/Qwen3-ASR-1.7B-zh-TW
[breeze25]: https://huggingface.co/MediaTek-Research/Breeze-ASR-25
[ascend]: https://arxiv.org/pdf/2112.06223
[csdialogue]: https://arxiv.org/html/2502.18913v2
[aishell4]: https://arxiv.org/pdf/2104.03603
[srb]: https://arxiv.org/html/2403.07937v3
[rwvoice]: https://arxiv.org/pdf/2607.14846
[speechcolab]: https://arxiv.org/abs/2403.08196v1
[openasr]: https://arxiv.org/html/2510.06961v2
