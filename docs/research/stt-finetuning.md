# 研究：Cohere Transcribe 能不能自行微調

狀態：第一輪資料蒐集（2026-12-12）。只查了公開資料，**還沒有實際跑過任何訓練**。
標「未驗證」的項目是推論或二手資料，動手前要先確認。

## 結論

可以微調，授權和技術上都沒有障礙，而且已經有人做過。但沒有官方的微調教學或訓練腳本，
要自己從 Transformers 的通用範例改。在投入之前，應該先用自己的錄音量出目前的錯誤率，
確認微調要解決的問題真的存在。

## 已確認的事實

| 項目 | 內容 | 來源 |
|---|---|---|
| 模型 | `CohereLabs/cohere-transcribe-03-2026`，2B 參數 | [發布文章][blog] |
| 授權 | Apache 2.0，可以修改、微調、商用 | [發布文章][blog] |
| 架構 | Fast-Conformer 編碼器 + Transformer 解碼器（cross-attention），以 cross entropy 訓練 | [發布文章][blog] |
| 訓練資料 | 約 50 萬小時的語音與文字配對 | [syvai 模型卡][syvai] |
| 語言 | 14 種，包含中文（Mandarin）、英文、日文、韓文 | [Cohere 文件][docs] |
| 取得方式 | Hugging Face 上是 gated，要先申請存取 | [模型頁][hf] |
| 載入方式 | `CohereAsrForConditionalGeneration` + `AutoProcessor`，需要 transformers 5.4.0 以上 | [模型頁][hf] |
| 不支援 | 時間戳記、說話者分離（diarization） | [Cohere 文件][docs] |

## 已經有人微調成功

- **Cohere 官方**：`cohere-transcribe-arabic-07-2026`，阿拉伯語 WER 從 9.06% 降到 5.28%。
  表示官方自己也用微調來加強單一語言。（[來源][arabic]）
- **社群 syvai**：`cohere-transcribe-diarize`，用全量微調（不是 LoRA）加上說話者標籤和時間戳記。
  表示微調甚至能教它新的輸出格式。訓練資料量和硬體沒有公開。（[來源][syvai]）
- **社群 Rlamas**：約旦方言，全量微調，WER 從 0.350 降到 0.190，訓練時用了 8-bit optimizer。
  沒有公開訓練程式碼。（[來源][jordan]）

## 還不知道的事

1. **沒有官方訓練腳本。** 模型卡只有推論範例。最可能的起點是 Transformers 的
   `run_speech_recognition_seq2seq.py`（`Seq2SeqTrainer`），但它能不能直接用在這個模型上，未驗證。
2. **LoRA 行不行。** 找到的三個例子都是全量微調，沒看到有人用 LoRA。不代表不行，只是沒有先例。
3. **硬體需求。** 未驗證。粗估：2B 參數全量微調，光是權重、梯度和 optimizer 狀態就要數十 GB 的
   顯示記憶體，單張 24 GB 的卡很吃緊（社群用 8-bit optimizer 應該就是這個原因）。
4. **需要多少資料。** 沒有公開的數字。
5. **`auto_map` 的坑。** 有移植專案提到設定檔的 `AutoModel` 對應到沒有輸出層的類別，
   要用 `AutoModelForSpeechSeq2Seq` 或直接指定類別。訓練前要確認。（[來源][ascend]）
6. **對背景人聲的表現。** 官方頁面沒有任何關於噪音、重疊說話、背景人聲的說明，只能自己測。

## 微調對 Voicecribe 可能有用的地方

| 想解決的問題 | 微調有沒有用 | 更便宜的做法 |
|---|---|---|
| 人名、專有名詞辨識錯 | 有用 | App 已經會把字典當 `prompt` 送出；先確認這個模型有沒有採用 `prompt`（未驗證） |
| 直接輸出台灣繁體和用語（軟體而不是軟件） | 有用，用繁體逐字稿訓練即可 | 目前用 OpenCC `s2tw` 轉字形，只換字不換用語 |
| 台灣口音、中英夾雜 | 可能有用 | 先量測；這個模型對中英夾雜的支援程度未驗證 |
| 辦公室背景人聲被辨識進去 | 可能有用：用「主要人聲 + 背景人聲」的混音訓練，讓模型學會只轉主要的人 | 見下一節 |

## 和 TSE（目標說話者抽取）的關係

「辦公室有其他人說話」有兩條路：

- **前處理（TSE）**：先把目標人聲抽出來，再送給辨識模型。文獻一再指出這種做法的抽取結果帶有
  人工痕跡，會讓只用乾淨語音訓練的辨識模型變差，所以才有「把抽取後的訊號和原始訊號混回去」
  之類的補救做法。（[arXiv 2404.14860][artifact]、[arXiv 2205.04433][remix]）
- **讓辨識模型自己變強**：用含背景人聲的資料微調，或直接訓練目標說話者辨識（TS-ASR）。
  沒有前處理的人工痕跡問題。（[arXiv 2308.05218][tsasr]）

所以如果量測後確認背景人聲是問題，微調是和 TSE 競爭的方案，兩者應該一起評估。

## 建議的下一步

依成本由低到高，前一步的結果決定要不要做下一步：

1. **量測現況。** 錄 30 到 50 句真實的辦公室口述（含有人在旁邊說話的），人工寫出正確文字，
   跑目前的模型算錯誤率，並把錯誤分類（專有名詞、用語、背景人聲、口音）。沒有這個數字，
   後面所有決定都是猜的。
2. **確認 `prompt` 有沒有作用。** 同一段音訊，有帶和沒帶字典詞彙各跑一次。
3. **確認訓練跑得起來。** 申請模型存取，用公開的小資料集跑幾百步，只確認流程會動、
   記憶體夠不夠，不求效果。
4. **用自己的資料小規模微調。** 第 1 步的錯誤類型決定要準備什麼資料。
5. **部署。** 微調後的模型放到 vLLM，在 App 的「設定 → 服務 → 模型」改名稱即可，App 不用改程式。

[blog]: https://huggingface.co/blog/CohereLabs/cohere-transcribe-03-2026-release
[hf]: https://huggingface.co/CohereLabs/cohere-transcribe-03-2026
[docs]: https://docs.cohere.com/docs/transcribe
[arabic]: https://huggingface.co/CohereLabs/cohere-transcribe-arabic-07-2026
[syvai]: https://huggingface.co/syvai/cohere-transcribe-diarize
[jordan]: https://huggingface.co/Rlamas/Cohere-Jordanian-Dialect
[ascend]: https://docs.vllm.ai/projects/ascend/en/main/tutorials/models/Cohere-Transcribe.html
[artifact]: https://www.arxiv.org/pdf/2404.14860
[remix]: https://arxiv.org/pdf/2205.04433v1.pdf
[tsasr]: https://arxiv.org/pdf/2308.05218v1.pdf
