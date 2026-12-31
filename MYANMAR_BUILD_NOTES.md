# Coffee Shop — Myanmar Language & Android APK CI မှတ်စု (Project Memory)

> ဒီဖိုင်က ဒီ repo ရဲ့ အနာဂတ် session အသစ်တိုင်း (AI ဖြစ်ဖြစ် လူဖြစ်ဖြစ်) အတွက် မှတ်ဉာဏ်။
> This file is the memory for every future session, so nothing starts from zero and no
> mistake is repeated. Facts below are verified from git history, real CI logs and the
> GitHub API — not from memory alone.
>
> Snapshot အတည်ပြုချက် — 2026-12-31:
> branch `feat/myanmar-language` · HEAD `e6afead` (rendering-fix commit push pending) ·
> **Run #16 = SUCCESS (17 မိနစ်)** · user ဖုန်းစမ်းပြီး — feedback ၃ ချက်ကို ပြင်ပြီး (§8) ·
> Artifact `CoffeeShop-Android-APK` (zip 37.3 MB → `CoffeeShop.apk` 38.4 MB, 2027-01-13 မှာ ပျက်မည်)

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

