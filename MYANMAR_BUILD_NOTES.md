# Coffee Shop — Myanmar Language & Android APK CI မှတ်စု (Project Memory)

> ဒီဖိုင်က ဒီ repo ရဲ့ အနာဂတ် session အသစ်တိုင်း (AI ဖြစ်ဖြစ် လူဖြစ်ဖြစ်) အတွက် မှတ်ဉာဏ်။
> This file is the memory for every future session, so nothing starts from zero and no
> mistake is repeated. Facts below are verified from git history, real CI logs and the
> GitHub API — not from memory alone.
>
> Snapshot အတည်ပြုချက် — 2026-12-31 (နောက်ဆုံး):
> branch `feat/myanmar-language` · Run #16/#17 = SUCCESS · Run #17 APK စမ်းပြီး — စာလုံး
> ပြဿနာ အမြစ်ကြီးရှာပြီး **MyanmarText renderer** တည်ဆောက်ပြီး (§9) — Run #18 စောင့်နေ။
> GameFont.Shape reorder hack ကို §8 မှ ဖယ်ရှားပြီး — §8 ② ရဲ့ ကောက်ချက်က **တစ်ဝက်မှား** သည် (§9 ကြည့်ပါ)။

---

## 0. နောက် session စတင်ချိန် checklist (session start checklist)

1. ဒီဖိုင်ကို အရင်ဖတ်ပါ။ ဖြစ်ပြီးသားကို ထပ်လုပ်မနေရ။
2. `git log -n 15 --oneline` နှင့် `git status` ကြည့်ပါ။ (Status မှာ ဖိုင်အားလုံး "M"
   ဖြစ်နေလျှင် စိတ်မပူနှင့် — အောက်ပါ §6 အချက် 4 ကို ကြည့်ပါ။)
3. နောက်ဆုံး workflow run ကို စစ်ပါ — GitHub → Actions → "Build Android APK"။
4. User က APK စမ်းသပ်ချက် feedback မပါလျှင် ကုဒ်အသစ် မရေးပါနှင့်။

---

## 1. လက်ရှိ အခြေအနေ (Current status)

- ✅ **Android Release APK ထုတ်နိုင်ပြီ** — GitHub Actions Run #16 မှာ အောင်မြင် (17 မိနစ်)။
- ✅ **Myanmar language feature အပြီး** — Menu မှာ ဘာသာပြောင်းခလုတ်၊ စာလုံးအားလုံး
  မြန်မာပြန်၊ Padauk font (အောက်ပါ §2)။
- ✅ **User ဖုန်းစမ်းသပ်ချက်ပြီး** — ဂိမ်း အလုပ်လုပ်၊ စာသား အများစု မြန်မာ ကောင်းကောင်းပေါ်။
  Feedback ၃ ချက် (label clipping၊ medial အလွန်း၊ typo) — အားလုံး ပြင်ပြီး (§8)၊
  **Run #17 = push စောင့်နေ**။
- ⏳ ကျန်ရှိချက် — §7 တွင် ရှုမြင်ရန်။

## 2. ဒီ branch ထဲမှာ ဘာတွေပါလဲ (What this branch adds)

ဘာသာစနစ်က upstream ရဲ့ English / Ukrainian ပုံစံအတိုင်း ဆက်ချဲ့ထားခြင်း:

| ဖိုင် | တာဝန် |
|---|---|
| `Assets/Scripts/Texts/Say.cs` | `enum Language { English, Ukrainian, Myanmar }`၊ ရွေးချယ်မှုကို `EngineStorage` (key `coffee-shop.language`) မှာ သိမ်း၊ `Say.It("…")` နဲ့ ဘာသာပြန် (Myanmar output ကို `GameFont.Shape()` နဲ့ draw ရန် ပြန်စီ — §8)၊ `Changed` event နဲ့ စာမျက်နှာ ပြန်ဆွဲ |
| `Assets/Scripts/Texts/Myanmar.cs` | ဂိမ်းစာတိုင်းရဲ့ မြန်မာပြန် (၆၇၀ လိုင်း)။ စာသား လွတ်နေလျှင် EditMode test မှာ မှားပြသည် |
| `Assets/Scripts/Texts/GameFont.cs` | Myanmar ဘာသာဖြင့် **Padauk** (`Fonts/Padauk-Regular`) ဖြင့် ရေးသည်။ Unity 6000 တွင် `Font.fallbacks` API မရှိ (commit `37580e9`) — dynamic font က အလိုအလျောက် OS font ကို fallback လုပ်သည်။ `GameFont.Shape()` = Myanmar medial draw-reorder (§8) |
| `Assets/Resources/Fonts/Padauk-Regular.ttf` (+`-Bold`) | Padauk — အခမဲ့ Unicode မြန်မာ font။ **Noto Sans Myanmar မဟုတ်ပါ** — ရွေးချယ်ခဲ့သည့် ဆုံးဖြတ်ချက် (Bold ပါ commit လုပ်ထားသော်လည်း လက်ရှိ load လုပ်သည်က Regular ချည်း) |
| `Assets/Scripts/Screens/Panels.cs` (~line 424) | Menu ရဲ့ ဘာသာပြောင်းခလုတ် — English → **မြန်မာ** → Українська → English အစီအစဉ်၊ ခလုတ်ပေါ်မှာ ဘာသာအမည်ကို အဲဒီဘာသာနဲ့ပင် ပြသည် (မြန်မာ / Українська / English) |
| `Assets/Scripts/Screens/UiKit.cs` (line 44, 55) | UI စာတိုင်းမှာ `GameFont.For(Say.Language)` ကို သုံးသည် |
| `Assets/Scripts/Texts/SignText.cs` | ဆိုင်ရှိ world signs တွေမှာလည်း font + `GameFont.WorldMaterial()` လိုက်သည် |
| `Assets/Tests/EditMode/LanguageTests.cs` | ဘာသာပြန်ချက် စစ်ဆေးခြင်း — မြန်မာ key လွတ်လျှင် test fail |

## 3. CI က APK ကို ဘယ်လို တည်ဆောက်သလဲ (Build recipe)

Workflow — `.github/workflows/android-release.yml` ("Build Android APK"):

- Trigger — `workflow_dispatch` (ကိုယ်တိုင်နှိပ်) + `feat/myanmar-language` သို့ push တိုင်း
  အလိုအလျောက် build။ `concurrency: build-android, cancel-in-progress` — build လည်နေစဉ်
  push လျှင် အရင် build ပျက်သွားသည်။
- **GameCI action များ မသုံးပါ။ UNITY_LICENSE (.ulf) မလိုပါ။** Secret နှစ်ခုတည်း —
  `UNITY_EMAIL` + `UNITY_PASSWORD` (Settings → Secrets and variables → Actions)။
- Image — `unityci/editor:ubuntu-6000.7.1f1-android-4.0.0`၊ docker run မှာ
  `--shm-size=2048m` (မပါလျှင် UDS client မတည်မြဲဘဲ crash — exit 134)။
- License — container အတွင်းမှာ `Unity.Licensing.Client --activate-all --include-personal
  --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"`။
- အဆင့်များ — ခလုတ်တို: disk နေရာလွတ် → checkout → **Library cache**
  (`Library-Android-6000.7.1f1-v2`) → **Gradle deps cache** + Maven Central mirror
  (GitHub runner IP တွေကို repo.maven.apache.org က HTTP 429 ပြန်လို့ ဖြေရှင်းချက်) →
  Step A import (`-refreshImportMode InProcess`, log to file, 30s heartbeat,
  3-signal stall watchdog) → Library cache save → Step B build
  (`-executeMethod CoffeeShop.EditorTools.AndroidBuildScript.BuildAndroidAPK -quit`) →
  logs + APK artifact တင်။
- Watchdog — editor log bytes (≥1 KB) / CPU jiffies (≥20) / build-disk (≥1 MB) —
  သုံးခုလုံး ၁၅ မိနစ် ရပ်နေမှ kill (diagnostics dump နှင့်အတူ)။
- Build script — `Assets/Editor/AndroidBuildScript.cs` → `build/Android/CoffeeShop.apk`
  (debug keystore — sideload အတွက် OK; Play Store အတွက် release keystore နောက်မှ)။
  အောင်လျှင် `EditorApplication.Exit(0)`၊ မအောင်လျှင် `Exit(1)`။

## 4. "၃ နာရီ → fail" ဇာတ်ကြောင်း — အမြစ်အကြောင်းရင်းများ (Failure history)

Run #12 နဲ့ #15 က "၃ နာရီလောက် လည်ပြီး fail" ဖြစ်ခဲ့သည်။ အမြစ်က **တစ်ခုတည်းမဟုတ်** —
မတူညီသော ထောင်ချောင်း ၃ ခုကို အစီအစဉ်လိုက် တူးဖော်ပြီးမှ အောင်မြင်ခဲ့သည်။

| Run | ကြာမြင့်ချိန် | ရောဂါ | အမြစ်အကြောင်းရင်းအစစ် | ဖြေရှင်းချက် (commit) |
|---|---|---|---|---|
| #5–#10 | ၂–၆ မိနစ် | GameCI ခေတ် အစောပိုင်း မအောင်မြင်မှုများ | .ulf/license၊ editor version၊ test/permission အမျိုးမျိုး | GameCI စွန့်ပစ် (`4dd5677`) |
| #11 | 114 မိနစ် | cancelled | နောက် push က အစားထိုး cancel | — |
| #12 | **190 မိနစ်** | Import အဆင့် တိတ်ဆိတ်၍ ရပ် | Out-of-process AssetImportWorker က QuickSearch (ASIAI0B) index ကို import ရင်း ဖျောက်ဆိတ်သွား — editor က worker ကို တစ်သက်လုံး စောင့် | `-refreshImportMode InProcess` (`61edc71`) |
| #13 | 34 မိနစ် | ကျန်းမာသော build ကို ကိုယ့်ဘာသာ kill | Log-only watchdog — Gradle/IL2CPP အဆင့်မှာ editor log သည် ၁၀ မိနစ်ကျော် တိတ်ဆိတ်နေသာမှု သာမန်ဖြစ်သောကြောင့် | 3-signal watchdog — log + CPU + disk (`b28cea5`) |
| #14 | 7 မိနစ် | Watchdog shell မှာ ကျိုး | awk လိုင်းများရဲ့ quote ကျိုးခြင်း | quoting fix (`1b0b80d`) |
| #15 | **187 မိနစ်** | Build က **အောင်မြင်ပြီးသား**၊ job က ၃ နာရီ လောင် | Editor က build ပြီးလျှင် မထွက် — Licensing heartbeat (~5 jiffies/30s) က watchdog ကို အမြဲ reset။ APK က `docker --rm` နဲ့အတူ ပျက် | `-quit` + `EditorApplication.Exit(0)` + meaningful-delta rule (`e6afead`) |
| #16 | ✅ **17 မိနစ်** | အောင်မြင် | — | — |

မှတ်သားစရာ — build log ထဲမှာ "852861041 bytes" ဆိုတာ **uncompressed** content အလေးချိန်
ဖြစ်ပြီး၊ တကယ့် APK က **38.4 MB** သာဖြစ်သည် (artifact အတွင်း တိုင်းတာအတည်ပြုပြီး)။
အမြစ်ရှာနည်း သင်ခန်းစာ — "၃ နာရီ → fail" ဟာ network/timeout တစ်ခုတည်း မဟုတ်ဘူး။
Editor log ကို **file ထဲ ရေးပြီး artifact တင်** ထားမှ နောက်ပိုင်း အမြစ်ဖော်နိုင်ခဲ့သည်
(`Unity-Editor-Logs` artifact)။

## 5. APK ဘယ်လို ရမလဲ / ဘယ်လို ထပ်တည်ဆောက်မလဲ (Get / rebuild the APK)

1. GitHub repo → **Actions** → "Build Android APK" → run နောက်ဆုံး success (ရှာမမြင်လျှင်
   artifact သက်တမ်းကြည့် — APK artifact သည် ၁၄ ရက်၊ logs သည် ၇ ရက် အတွင်း ပျက်သည်)။
2. Run page အောက် **Artifacts** → `CoffeeShop-Android-APK` ကို download။
3. zip ကို ဖွင့်လျှင် `CoffeeShop.apk` ရသည် — ဖုန်းမှာ "unknown sources" ခွင့်ပြုပြီး install။
4. ထပ်တည်ဆောက်လိုလျှင် — Actions → "Build Android APK" → **Run workflow** →
   branch: `feat/myanmar-language` → Run။ (branch သို့ push တိုင်းလည်း အလိုအလျောက်
   build ဖြစ်သည် — စာတမ်း md commit တစ်ခုတည်း push လုပ်လျှင်လည်း Run အသစ် ~၂၀ မိနစ်
   လည်မည်။ စိတ်မပူနှင့်၊ docs-only ဖြစ်သဖြင့် လုံခြုံသည်။)

## 6. နောက် session တိုင်းအတွက် စည်းမျဉ်း (Rules — do / don't)

1. **GameCI action / UNITY_LICENSE (.ulf) မသုံးပါနှင့်** — user မှာ PC မရှိ၊ .ulf မဖန်တီးနိုင်။
   Email+password activation ကိုသာ သုံး (Run #16 က သက်သေ)။
2. **Token** — `GH_TOKEN` environment variable ဖြင့်သာ သုံး။ ဖိုင် / repo / commit ထဲ
   ဘယ်တော့မှ မရေးပါနှင့်။ Sandbox restart လျှင် env ပျက်သည် — push မလုပ်ခင် user ကို ပြန်တောင်း။
3. **Cron / scheduled build မဖန်တီးပါနှင့်** — user ရဲ့ စည်းမျဉ်း။
4. **Local clone မှာ ဖိုင်အားလုံး "M" ဖြစ်နေလျှင်** — file mode (100644→100755) အသွင်
   သာဖြစ်ပြီး အချက်အလက် တစ်လုံးမျှ မပြောင်း (`git diff` = 0 insertions)။
   `git add <file>` ကို တစ်ခုချင်းသာ — **`git add -A` / `git add .` မသုံးပါနှင့်**။
5. **Myanmar feature ကို အသစ် မစတင်ပါနှင့်** — §2 တွင် ပြီးသမျှ စာရင်းရှိ။
6. Unity version သည် `6000.7.1f1` — `ProjectVersion.txt` / workflow image / Library
   cache key သုံးခု တစ်နေရာတည်း လိုက်နေရမည်။
7. စာသား (texts) ပြင်လျှင် EditMode `LanguageTests` ကို မမေ့ပါနှင့် — key လွတ်လျှင်
   fail ဖြစ်သည်။

## 7. ကျန်ရှိသော အလုပ်များ (What remains on this branch)

- [x] User ရဲ့ Run #16 APK ဖုန်းစမ်းသပ်ချက် feedback — clipping၊ medial အလွန်း၊ typo — §8 မှာ ပြင်ပြီး။
- [x] Feedback ပေါ်မူတည်း လိုအပ်သော ပြင်ဆင်မှုများ (Run #17 — push နှင့် CI စောင့်ဆိုင်း)။
- [ ] Run #17 အောင်မြင်မှု အတည်ပြုပြီး APK အသစ် ဖုန်းမှာ ထပ်စမ်း — ြ/ွ ဘယ်ဘက်ရောက်မှု၊
      label အက္ခရာ မဖြတ်မှု၊ ဘာသာပြောင်းခလုတ်။
- [ ] (နောက်ပိုင်း၊ Play Store တင်လျှင်) Release keystore နှင့် လက်မှတ်ထိုးခြင်း။
- [ ] (လိုအပ်လျှင်) `Padauk-Bold` ကို ခေါင်းစဉ်များအတွက် သုံးရန် စဉ်စားခြင်း။
- [ ] (အဝေး) TMP/ATG နှင့် အပြည့်အစုံ shaping — Unity upgrade လို (§8 အကန့်အသတ်များ ကြည့်)။

## 8. Run #16 ဖုန်းစမ်းသပ်ချက် feedback နှင့် ပြင်ဆင်ချက်များ (2026-12-31)

> **⚠️ §8 ② (medial reorder hack) သည် Run #17 မှာ စမ်းပြီး — အလုံအလောင် မဟုတ်တော့ပါ။
> အမှန်တွေ့ရှိချက်နှင့် နောက်ဆုံးပြင်ဆင်မှုကို §9 တွင် ဖတ်ပါ။ §8 ① (Overflow fix) နှင့်
> §8 ③ (typo) သည် တန်ဖိုးရှိဆဲ။**

User ဖုန်းစမ်းချက် — ဂိမ်းကောင်း၊ စာသား အများစု မြန်မာ ကောင်း။ တွေ့သည့် ပြဿနာ ၃ ချက်
နှင့် အမြစ်ရှာပြီး ပြင်ဆင်မှု:

**① 3D ဝန်ထမ်း label (စာရင်းကိုင်၊ မာကက်တင်းအမှုထမ်း၊ အဝယ်တော်) အပေါ်/အောက် အက္ခရာ ဖြတ်**
- အမြစ် — `UiKit.Fit()` မှာ `verticalOverflow = VerticalWrapMode.Truncate`။ Padauk line
  height = **1.475 em** (built-in font ~1.31 em)၊ ဝန်ထမ်း tag = 220×50 box — ်/ီ (အပေါ်)၊
  ု/့ (အောက်) တွေ box ထဲ မတတ်လို့ ဖြတ်ခြင်း။
- ပြင်ဆင် — **`Overflow`** သို့ ပြောင်း (တစ်ခြား box မထိခွင့် — စာလုံး ဘယ်တော့မှ ဖြတ်မခံ)။
  BestFit သည် Overflow မှာ height အတွက် မလျှော့တော့ဘဲ width အတွက်သာ လျှော့သည် —
  စာလုံး အနည်းငယ် ကြီးလာပြီး tag က LowerCenter အတိုင်း အပေါ်ဆီ ဖြန့်ပြနေမည်။

**② ြ/ျ/ွ/ှ (medials) အက္ခရာရဲ့ ညာဘက်မှာ ပေါ်နေတာ (အလွန်း)**
- အမြစ် — **Unity 6000.7 legacy UI.Text / TextMesh မှာ complex script shaping လုံးဝ မရှိ**
  (HarfBuzz မပါ — စာလုံးတွေက store အစီအစဉ်အတိုင်း ဆွဲသည်)။ Unicode Myanmar မှာ medial
  တွေက base consonant ရဲ့ **နောက်မှာ** သိမ်းသော်လည်း မြင်ရမှာက **ဘယ်ဘက်** — အဲဒါကြောင့်
  `မြန်မာ` မှာ ြ က မ ညာဘက် ပေါ်၊ `စွမ်းဆောင်မှု` မှာ ွ သီးခြားပေါ် (user screenshots နဲ့
  အတည်ပြု)။ ဆိုင်ပျား `ကော်ဖီဆိုင်` ကောင်းရခြင်းက အဲဒီစကားလုံးထဲ medial မပါလို့သာ။
- ရွေးချယ်မှု — TextMeshPro Advanced Text Generator (HarfBuzz) သည် ugui 7.x / Unity 6.7+
  experimental ဖြစ်ပြီး legacy Text ကို မဖုံး၊ UiKit/Panels/Floaters/SignText အားလုံး
  refactor လုပ်ရ — **မလုပ်ရဘဲ** C# pre-shaper ကို ရွေး။
- ပြင်ဆင် — **`GameFont.Shape(text)`** (GameFont.cs ထဲ): medial run (`U+103B`–`U+103E`) ကို
  base consonant (`U+1000`–`U+1021`) ရှေ့ကို ရွှေ့။ `Say.It()` ရဲ့ Myanmar branch မှာ ခေါ် —
  uGUI Text / TextMesh signs / floaters / tags အားလုံး တစ်နေရာတည်း ဖုံးသည်။ **Stored
  dictionary တန်ဖိုးများ လုံးဝ မပြောင်း** — draw ရန် အချိန်မှာသာ ပြန်စီ။
- စစ်ဆေးမှု — sandbox Python simulation (624 pairs၊ 503 medial values၊ problems 0) +
  Padauk font နှင့် stored/shaped render တိုက်စား — ြ/ွ ဘယ်ဘက် ရောက်မှု မြင်ရ။
- Test ၂ ခု ထည့် — `Myanmar_MedialsMoveInFrontOfTheirLetter`,
  `Myanmar_TextsLeaveSayShapedForDrawing` (LanguageTests.cs)။ **CI workflow မှာ EditMode
  test run မထား** (APK build ချည်းသာ) — test လိုချင်ရင် docker နဲ့ ကိုယ်တိုင် run ပါ။
- Shape သည် idempotent **မဟုတ်** (shaped စာကို ထပ် shape လျှင် ယခင် စကားလုံးရဲ့ consonant
  ဆီ ပြန်တွယ်သွားနိုင်) — သို့သော် `Say.It` သည် stored value ကိုသာ shape လုပ်သဖြင့်
  output deterministic; shaped စာကို key အဖြစ် ခေါ်မိလျှင် dictionary miss → input ပြန်ရမှု
  (visual မပျက်)။

**③ Typo 'ထပ်မံ ကိုးစားပါ' → 'ကြိုးစားပါ'**
- စစ်ကြည့်လျှင် **ပြင်ပြီးသား** (line 207 မှန်နေသည်) — ယခင် session က `fix_myanmar_typos.py`
  နှင့် ၄ ချက် ပြင်ခဲ့ပြီးဖြစ်သည်။ Myanmar.cs တစ်ခုလုံး ထပ်သုံးသပ် — အစားထိုးသင့်သည်
  ထပ်မတွေ့။

**Shape ဖြေရှင်းနိုင်သော်လည်း မဖြေရှင်းရသေးသည့် အကန့်အသတ်များ (အပြည့်အစုံ shaping လိုသည်):**
- kinzi / consonant stack (္) — font GSUB မလိုမဖြစ် (`သင်္ချာ`, `အင်္ဂလိပ်` — လက်ရှိပုံစံ)
- ော ligature — ေ + ာ သီးခြားပေါ်ဆဲ (ဆိုင်ပျား ဖတ်လို့ရအောင် နီးစပ်)
- ိ/ီ/ု စသည့် zero-width mark positioning — ခန့်မှန်းသာ
- အပြည့်အစုံ solution (အနာဂတ်) — Unity upgrade + TMP Advanced Text Generator
  (dynamic TMP font asset + project setting) — လုပ်လျှင် `GameFont.Shape` ခေါ်ဆိုမှုကို
  `Say.It` ထဲမှ ဖျက်ရန်သာ။


## 9. Run #17 တုန့်ပြန်ချက် — MyanmarText renderer (2026-12-31, နောက်ဆုံးအချက်အလက်)

User Run #17 APK စမ်းပြီး — စာလုပ်ကျဉ်း၊ စာလုံးပုံစံကွဲ၊ **Run #16 နှင့် #17 တူညီနေသလို**
ခံစားရသည်။ စစ်ဆေးချက် (Run #17 editor logs + HarfBuzz/FreeType တိုက်စားမှု + ဖုန်း
screenshot zoom များ) မှ ရသော **အမှန်တွေ့ရှိချက်များ**:

### ၉.၁ မှန်ကန်သော အချက်အလက်များ (HarfBuzz ဖြင့် သက်သေပြပြီး)

1. **Run #17 တွင် code ပြန် compile ဖြစ်ခဲ့သည်** (import log line 357) — "တူညီနေသလို" =
   reorder hack ရဲ့ ပြောင်းလဲမှု မမြင်လောက်သောကြောင့်သာ။ ပိုဆိုးသွားသည်: reorder hack
   (ျ ြ ွ ှ အားလုံးကို ရှေ့တိုး) က **ွ ှ ျ တို့ကို လွန်ဆွဲခွာသွားစေခဲ့သည်**။
2. **ပုံမှန် cluster များအတွက် storage order = draw order** — Padauk ရဲ့ default cmap
   glyph များ (ျ=442 ွ=470 ှ=479 ိ=409 ီ=413 ့=434 ်=438) တွင် zero/negative lsb ပါပြီး
   pen + minX မှာ ဆွဲလျှင် အလိုအလျောက် တွယ်ပါသည်။ HarfBuzz output သည် glyph အသစ်
   အစားထိုးခြင်း မဟုတ်၊ နေရာလေး နှိပ်ခြင်းသာ (xoff ≤ 0.2em)။
3. **ြ (U+103C) တစ်ခုတည်းကို ရှေ့တိုးရမည်** — hb output "မြန်မာ" = [ြ, မ, န, ်, မ, ာ]:
   ြ ကို အရင်ဆွဲပြီး အက္ခရာက ဘိုးလ်ပေါ် ပန်းချီဆွဲကပ်သည် (wrap-around look)။ ျ ွ ှ =
   storage အတိုင်းသာ။ **Run #17 က အားလုံး တိုးမှား၊ §9 renderer မတိုင်ခင် v1 က ြ လည်း
   မတိုးမှား** → နောက်ဆုံး = ြ တစ်ခုတည်း တိုး။
4. **Legacy text မှာ တကယ်ပျက်နေတာက kinzi (င်္) + stack (္C)** — ြ dotted circle (.notdef
   ပုံစံ) ထွက်ပြီး inline ဆွဲသည် ("သင်္ချာ", "သစ္စာခံ", "ပစ္စည်း" — ၄၉ နေရာ)။ ဒါက string
   trick နဲ့ မဖြေရှင်းနိုင် → **glyph နေရာချ renderer လိုသည်**။
5. Padauk vertical metrics: hhea ascent 0.986em, descent 0.488em, line = 1.475em။
   Unity 6 တွင် TMP / legacy Text များတွင် Myanmar shaping **မရှိသေး** (UI Toolkit
   Advanced Text Generator = HarfBuzz ရှိသော်လည်း uGUI canvas များကို မဖုံး)။

### ၉.၂ တည်ဆောက်ပြီးသော တည်ဆောက်စွမ်း (commit ဒီတစ်ခါတွင်)

| ဖိုင် | တာဝန် |
|---|---|
| `Assets/Scripts/Texts/MyanmarShape.cs` | pure C# layout — storage order + ြ reorder + kinzi (င ် ္ ဖျက်ပြီး အက္ခရာပေါ်တွင် င ် အသေး ဆွဲ: scale 0.50, dx -0.15, dy +0.42) + stack (္ ဖျက်ပြီး အောက်မှာ အက္ခရာ ထပ်ဆွဲ: scale 0.82, dx -0.43, dy -0.45) + ွှ (ှ ကို ွ အောက်: dx +0.15, dy -0.25) + space wrap + long-word cluster cut။ IMetrics interface — Unity မပါဘဲ test စစ်နိုင်။ |
| `Assets/Scripts/Screens/MyanmarText.cs` | `Text` subclass — `OnPopulateMesh` override။ `MyanmarText.SwapOn(text)` = legacy Text ကို destroy + property အားလုံး ကူး။ UiKit.Text/Button များမှ Myanmar ဖြစ်လျှင် swap — **PlayScreen/Panels/Floaters ကုဒ် မပြောင်းရ** (Text subclass ဖြစ်သဖြင့် .text/.color/Outline/SetState အားလုံး အလုပ်လုပ်)။ best-fit shrink, 9-anchor, wrap — ကိုယ်ပိုင် implementation။ CharacterInfo minX/maxX/minY/maxY (int, baseline-relative) သုံးသည် — Unity ၏ TextGenerator နည်းတူ။ |
| `Assets/Scripts/Texts/MyanmarWorldText.cs` | ဆိုင်ပျား (TextMesh) အတွက် mesh နှင့် ဆွဲ — fontSize 64, MiddleCenter, scale = characterSize/10။ TextMesh.enabled=false ထားပြီး MeshFilter/MeshRenderer တူကို သုံးသည်။ |
| `SignText.cs` | Myanmar ဖြစ်လျှင် MyanmarWorldText; အခြားဘာသာ = TextMesh လမ်းကြောင်းဟောင်း။ |
| `Say.cs` / `GameFont.cs` | `GameFont.Shape` **ဖျက်ပြီး** — Say.It သည် stored တန်ဖိုး မှန်အတိုင်း ပြန်သည်။ |
| `LanguageTests.cs` | test အသစ် ၇ ခု — `Myanmar_StorageOrderIsTheDrawOrder`, `Myanmar_RaWrapsAroundItsLetter`, `Myanmar_KinziIsDrawnAboveTheNextLetter`, `Myanmar_StacksDrawBelowTheirLetter`, `Myanmar_WaAndHaInOneSyllableStayReadable`, `Myanmar_LayoutWrapsAtSpacesAndCutsLongWords`, `Myanmar_TextsLeaveSayUnshapedForTheShaper`။ |

### ၉.၃ စည်းမျဉ်းအသစ် (နောက် session အတွက်)

- Myanmar စာသား **stored တန်ဖိုးကို ဘယ်တော့မှ မပြင်နှင့်** — shaping က draw အချိန်မှာသာ။
- ြ reorder သည် **ြ အတွက်သာ** — ျ ွ ှ ကို တိုးမိလျှင် Run #17 ပုံစံ ပြန်ပျက်မည်။
- Constants ပြင်လျှင် `scripts/tune_constants.py` (sandbox) ဖြင့် HarfBuzz target နှင့်
  ပုံစံတိုက်စားပြီးမှ — တိုက်ရိုက်ကိန်းထည့်မနေနှင့်။
- Coordinate rule: dynamic font အတွက် 1 font px (fontSize တန်ဖိုး) = 1 canvas local
  unit (pixelsPerUnit = canvas.scaleFactor နှင့် ပိုင်းပြီး ပြန်ရ)။

---

## 10. Engine package refactor နှင့် merge (2027-01-02) — adapter ဗိသျကာအသစ်

Upstream (WebArtWork master) က engine code များကို **package ၂၄ ခု** (IT-Kamianets repos,
`Packages/manifest.json` တွင် tag pin) အဖြစ် ခွဲထုတ်ခဲ့သည်။ `Say.cs`, `SignText.cs`,
`UiKit.cs` တို့ကို package များထဲ ရွှေ့သဖြင့် ဤ branch မှ တိုက်ရိုက် ပြင်လို့ မရတော့ပါ။
ဆုံးဖြတ်ချက် — **in-repo adapter** (package များကို upstream အတိုင်း ထား၊ repo fork မလုပ်):

| ဖိုင် (အသစ်) | တာဝန် |
|---|---|
| `Assets/Scripts/Texts/Texts.cs` | `Say` package adapter — `Texts.Myanmar` = `(Language)2` (enum cast), `Texts.It()` = Myanmar book ကို အရင် lookup ပြီး `Say.It` သို့ ကျဆင်း, `Texts.Load()` = package `Say.Load()` ပြီးမှ stored Myanmar (int 2) ကို ပြန် Use (package Load က English/Ukrainian သာ သိသဖြင့် coercion ဖြစ်သည်), `Texts.SetState/Raw/Stopwatch/Duration` wrapper |
| `Assets/Scripts/Screens/MmKit.cs` | package `UiKit` (sealed) wrapper — text ကို အရင် `Texts.It()` ဖြင့် ပြန်ပြီးမှ kit သို့ ပေး၊ Myanmar ဖြစ်လျှင် label ပေါ် `MyanmarText.SwapOn` + Padauk font + overflow settings (feat UiKit ၏ Fit logic)။ InputField တွင် placeholder/textComponent ကို swap ပြီး **field ပေါ် ပြန်တပ်ရမည်** (SwapOn က Text ဟောင်းကို DestroyImmediate လုပ်သည်) |
| `Assets/Scripts/Texts/WorldSign.cs` | feat branch ၏ `SignText.cs` ကို နာမည်ပြောင်း port — package SignText နှင့် မနာမည်တူစေရန်။ `ShopSceneBuilder.Sign()` နှင့် `MenuBoard` တွင် `WorldSign` သုံး |

### ၁၀.၁ စည်းမျဉ်းအသစ် (နောက် session အတွက်)

- Game code တွင် **`Say.It` ကို မရေးပါနှင့်** — `Texts.It` သာ။ `Say.Language`, `Say.Changed`,
  `Say.Choose`, `Say.Fixed` (package) ကို တိုက်ရိုက်သုံးနိုင်သည် (Myanmar = `Texts.Myanmar` cast)။
- Panel များ၏ `_kit` field/param type သည် **`MmKit`** — package `UiKit` static (`UiKit.Money`,
  `UiKit.Look` စသဖြင့်) များကိုမူ တိုက်ရိုက်သုံး။ Kit မှ ပြန်ရသော label အသစ်တွင် Myanmar hook
  လိုလျှင် `MmKit` ထဲသာ ထည့်ပါ။
- ဘာသာပြန် အသစ်ထည့်လျှင် `Ukrainian.Texts` မှာလည်း ရှိရမည် (test)။ Myanmar book သည်
  `Ukrainian.Texts ∪ SimUiTexts` အားလုံးကို ဖုံးရမည် — `Myanmar_HasEveryTextOfTheCatalog` test
  ဖြင့် စစ်သည်။ master merge တွင် key ၁၁၂၇ ခု အသစ် ထည့်ခဲ့ပြီး (production, social, journal,
  street content) — စုစုပေါင်း ၁၇၅၁။
- `LanguageTests.ScreenFiles()` သည် master စာရင်း (၆၀ ဖိုင် + WorkRun package path) — feat
  စာရင်းမဟုတ်တော့ပါ။ `Screens/UiKit.cs` entry ကို ဖျက်ပြီးသား (ဖိုင် မရှိတော့)။
- Menu layout: ဘာသာပြောင်းခလုတ် y=124 h=72၊ တစ်ဆင့် 86 — master ၏ Power cuts ခလုတ် (y=296)
  အပါအဝင် ၇ ခု။ Save-and-quit (desktop သာ) y=640၊ Move text y = mobile 650 / desktop 730။
- compile စစ်ခြင်းကို CI (APK build) ဖြင့်သာ လုပ်နိုင်သည် — sandbox တွင် Unity မရှိ။

### ၁၀.၂ Run #25 failure — အမြစ်အကြောင်းရင်း (2027-01-02)

- Error — `Assets/Scripts/Texts/Texts.cs(42,60): error CS0246: 'UiKit' could not be found`
  ("Import Unity project (Android)" step, Roslyn အတည်ပြု — assembly ထဲ အမှား **တစ်ခုတည်း**)။
- အမြစ် — `Texts.cs` တွင် `UiKit.Look` signature ရှိသော်လည်း `using ITKamianets.Engine.SimUi;`
  မထည့်ထား (MmKit.cs တွင် ထည့်ထားပြီးသား)။ Fix — using တစ်ကြောင်း ထည့်။
- သင်ခန်းစာ — sandbox local check က false positive များ (`x.Look` field access၊ ဂိမ်းကိုယ်ပိုင်
  `Look` field/method နာမည်များ၊ fully-qualified `ITKamianets.Engine.UI.UiShapes`) ဖြစ်နိုင်သဖြင့်
  ရလဒ်ကို လက်ဖြင့် အတည်ပြုမှသာ ယုံပါ။ CI log အရ editor log ကို artifact အဖြစ်သာ ကြည့် —
  job log ထဲ "error CS" မပါ (Unity log ဖိုင်အတွင်းသာ)။

### ၁၀.၃ Run #26 failure — package API များသည် UiKit ကို တိုက်ရိုက်တောင်းသည် (2027-01-02)

- Error ၁၇ ခု — CS1503/CS0029 (`MmKit` → package `UiKit` convert မရ) 14 ခု + `CrmPage.Kit` field type
  ၂ ခု + `Texts.cs(28)` CS1061 (`Myanmar.Texts` သည် class `Texts` အတွင်း const `Myanmar` နှင့်
  shadow ဖြစ်သည်)။
- အမြစ် — package `CrmLook.Stat/Pill/Header`, `HandDevice.Shell`, `Floaters`, `Tablet`, `Phone`
  တို့သည် **package UiKit ကို param အဖြစ်** တောင်းသည် (UiKit sealed ဖြစ်၍ subclass မရ)။
- Fix — `MmKit.Engine` (package kit ကို ပြန်ပေး) + `MmKit.ShapeAll(root)` (package က ဆွဲပြီးသော
  label အားလုံးကို MyanmarText လုပ် — MmKit က ဆွဲထားပြီးသားများ ကျော်) + `MmKit.Stat/Pill/Header`
  wrappers (pre-translate + Engine ပေး + ShapeAll) + `CrmPage.Kit` type MmKit + Texts.cs alias
  `MyanmarBook`။
- သတိ — device chrome (Tablet/Phone) တွင် ShapeAll **မလုပ်ရ** — `HandDevice.Clock` protected
  reference ကို အတွင်းပါး update လုပ်သဖြင့် SwapOn လုပ်လျှင် stale ဖြစ်သည်။ Device chrome သည်
  Latin/digits သာ (legacy Text ဖြင့် ကောင်း)၊ မြန်မာဆိုင်နာမည် label တစ်ခုသာ unshaped ကျန်မည် —
  သိထားသည့် ကန့်သတ်ချက်။

### ၁၀.၄ Run #27 failure — PlayMode test အတွင်း package API (2027-01-02)

- Error တစ်ခုတည်း — `RoomPlayTests.cs(865)`: test ရဲ့ fake CRM program က `CrmLook.Stat(on.Kit, ...)`
  ခေါ်သည် (`CrmPage.Kit` ကို MmKit ပြောင်းပြီးသည်နှင့်)။ Fix — `MmKit.Stat(on.Kit, ...)` wrapper။
- သင်ခန်းစာ — package-API sed များကို `Assets/Scripts` ကိုသာ ကန့်သတ်ခဲ့လို့ `Assets/Tests` က လွတ်သည် —
  နောက်အကြိမ် pattern ရှာသောအခါ Tests folder ပါ ရှာပါ။
