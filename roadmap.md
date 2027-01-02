# Coffee Shop Business Simulator: roadmap

Goal: make the simulator close to a real coffee shop, and then connect real software to it.

Written 2026-12-28 from a review of version 0.1.0 on `master`. Status: see the table. The owner approved all ten phases on 2026-12-28. The order is a recommendation.

**For the agent who builds this:** read `AGENTS.md` first, then "Rules for every phase" here, then one phase. Build one phase at a time, each in its own pull request to `master`. When a phase is done, tick it in the table and write what changed from the plan.

| # | Phase | Needs | Size | Status |
| --- | --- | --- | --- | --- |
| 1 | [Stock and suppliers](#1-stock-and-suppliers) | | Large | [x] 2026-12-28 |
| 2 | [Receipts, payments and the till](#2-receipts-payments-and-the-till) | 1 | Large | [x] 2026-12-28 |
| 3 | [Staff as people](#3-staff-as-people) | | Large | [x] 2026-12-28 |
| 4 | [Taxes, contracts and bills](#4-taxes-contracts-and-bills) | 2, 3 | Medium | [x] 2026-12-28 |
| 5 | [Menu and prices](#5-menu-and-prices) | 1, 2 | Medium | [x] 2026-12-28 |
| 6 | [Location and competitors](#6-location-and-competitors) | 4, 5 | Large | [x] 2026-12-28 |
| 7 | [Equipment](#7-equipment) | 4 | Medium | [x] 2026-12-28 |
| 8 | [Outside events](#8-outside-events) | 1, 7 | Medium | [x] 2026-12-28 |
| 9 | [Regular guests](#9-regular-guests) | 2, 5 | Medium | [x] 2026-12-28 |
| 10 | [Goals, loans and a second shop](#10-goals-loans-and-a-second-shop) | 4, 6 | Large | [x] 2026-12-28 |
| 11 | [Interiors from VRoom](#interiors-from-vroom) | | Large | [x] 2026-12-28 in the game; templates and access in VRoom are open |
| 12 | [Waiter Cloud](#waiter-cloud) | | Medium | [x] in the list and on the devices of every role 2026-12-29; [x] a folder and a guide for [software of other teams](#software-of-other-teams) 2026-12-30 |
| Later | [Real software](#after-the-ten-phases-real-software) | 1, 2 | | [ ] |

## What the game does now

| Topic | Now | Code |
| --- | --- | --- |
| Time | One game minute is one real second. A day is 750 ticks: 720 open (8:00 to 20:00) and 30 for the night. So 30 game days are 6.25 real hours, and one real day away is 115 game days | `Business.cs` |
| Guests | Demand from rating, interior, price level, marketing, followers and programs; weights for each hour; weekends 1.2 | `Demand`, `WorkOutArrivals` |
| Orders | One of six drinks, all equally likely, and maybe one dessert | `NextOrder` |
| Ingredients | A cost taken from the cash at each sale, times 1.15 for waste. Nothing can run out | `Complete`, `WorkOutRates` |
| Prices | Three levels for the whole menu | `Catalog.PriceFactors` |
| Staff | Hired at once, 12 hours a day, 7 days a week, paid every minute. Skill never changes, nobody quits. Pauses exist | `Employee`, `Service.cs` |
| Tax | 5% of sales, plus up to 4% of fines without an accountant and accounting software | `WorkOutRates` |
| Failures | 13 kinds, recorded by the programs as negative activities | `Failures.cs` |
| Reports | One `Ledger` a day, 60 kept | `BusinessState.cs` |

Sales are already realistic: about 7,000 hryvnia a day alone, 10,900 with a barista and a cashier, 15,900 with one person in each of the 8 roles. An owner of Ukrainian coffee shops gives 8,000 to 12,000 as normal [1]. **Keep the small team in that range after every phase.**

## Rules for every phase

### Logic

1. All rules go into `Assets/Scripts/Business/`, plain C#. Put each phase into its own file as `partial class Business` (like `Failures.cs`), not into `Business.cs`.
2. **Time away equals time watched.** Only `Chance.Of(number, kind)`, never `UnityEngine.Random` or the clock. The kinds 11 to 181 are partly taken: use 200 and above, and keep a comment with the range of each phase.
3. When something that `WorkOutRates` reads changes, set `_ratesReady = false` (or `_arrivalsReady = false` when only arrivals change). If you forget it, a saved and loaded game gives other numbers.
4. Never put a call with an effect into the arguments of `listener?.Something(...)`. Nobody listens while the game is closed, so it would not run. This was a real bug.
5. **The game must run well without the player.** One night away is about a month of business. Every new decision (ordering, shifts, paying) needs an automatic default that works, only a little worse than a good player. Coming back must never mean "everything died because milk ran out".
6. A closed shop stands still. The owner alone always earns a profit, so there is always a way out of debt.
7. Playing a role by hand is never worse than only managing.

### Money

8. Today `start + Total.Profit == Cash` in `Books_Balance`. Phases 1, 2, 4 and 10 make cash and profit different things, as in real life. Extend the test, never delete it:
   `Cash + StockValue + CardMoneyOnTheWay - UnpaidBills - LoanLeft == StartCash + Total.Profit - Invested`
   Each term arrives with its phase. `Invested` is what was spent on interiors, programs and equipment.
9. Add each new cost to `Ledger` with its line in `Costs` **and** in `Since`, a row in `Panels.Reports`, and the report after time away where it matters.
10. Do not count anything twice. Phases 1 and 3 replace factors and failures that exist now; the phase says which.

### Saves

11. New fields in `BusinessState` need a default that suits an old save. Test it: remove the new fields from the JSON, load, advance 10 days (see `OldSave_WithoutAJournalLoads`).
12. Ids in saves never change. New ids are lower case with dashes.
13. A save stays under 60,000 characters after a long game (`ServiceTests`). Cap every list. If a phase needs more, change the limit on purpose and write why.
14. A year away is calculated in under 20 seconds (`AYearAway_IsQuick`). It takes 11 to 17 now, so there is little room. Do the heavy work once an hour or once a day, not each minute, and allocate nothing in `Step`.

### What the player sees

15. Views only show. They never decide a sale.
16. English and Ukrainian in the same change, no em dash, values through `Say.It("...", x)`. Add new files with texts to the list in `LanguageTests`.
17. New steps of work by hand need a `Spot`, a `WorkSpot` in `ShopSceneBuilder.Work.cs`, a `Tip`, and a real time in `Timings` with its source in `README.md`.
18. The bottom bar has eight buttons and is full. New things go into tabs of a panel that exists (as `In your shop` in `CRM`), not into a ninth button.

### Programs and activities

19. Each phase says what its program records. A new kind of activity needs an id in `ActivityIds` and words in `JournalTexts`; a failure also needs a row in `Failure.All`.
20. Without the program the thing still happens, but the owner sees less. That is why a program is worth buying.
21. What another business game would need too goes into a package without words or prices of the coffee shop. Every package has its own repository `IT-Kamianets/3d-unity-<name>`; the game takes it at a tag.

### Definition of done

- [ ] EditMode and PlayMode tests are green, with new tests for the phase.
- [ ] A test compares away with watched, with a save and a load in the middle of an hour.
- [ ] `EveryRoleAndProgram_EarnsItsKeepInAFullBusiness`, `FirstHires_PayOff`, `OwnerAlone_AlwaysPaysTheRent` and `GoodWork_IsBetterThanOnlyManaging` pass. If one fails, change numbers in `Catalog`, not the test. If a rule itself has to change, ask the owner.
- [ ] New screens were looked at in both languages, at 1600 x 900 and at 1560 x 720 (add them to `PhotoTour`).
- [ ] `README.md`, `AGENTS.md` and this file are up to date, and so is `3d/roadmap.md` in the workspace repository.
- [ ] `git checkout -- Assets/Generated/Materials` before the commit: Unity changes three `Glow` materials without a reason.
- [ ] No release, no tag, no merge. The owner does that.

---

## 1. Stock and suppliers

**Why.** In a real shop money goes into the fridge before it comes back through the till. Real till systems count stock with recipes, so this is also the base for real software.

**Rules**
- Ingredients with a unit, a price, a shelf life and a pack size: beans, milk, plant milk, tea, cups with lids, sugar, bought desserts, and flour, eggs and butter for baking.
- Every drink and dessert has a recipe, for example an espresso is 18 g of beans and one cup. Set unit prices so that each recipe costs within 5% of today's `Drink.Cost`. Then the balance starts where it is now.
- Stock is kept in batches with the day it expires. The oldest is used first. What expires is thrown away at night and counted.
- Two or three suppliers: price, delivery time, smallest order, reliability. An order arrives on its day in the morning, or late, or short.
- An item that ran out cannot be sold. The guest takes another drink or leaves, and may write the review `no-milk`, which exists already.
- **Automatic orders:** for each ingredient a level to order at and an amount. On by default with good values. A purchasing manager sets them better and picks the best supplier. Without one, the owner orders a little too much, so more expires.

**Replace, do not add:** the 1.15 waste factor, the purchasing and stock discounts in `_ingredientFactor`, and `SuppliesFactor`. The failures `spoiled`, `short-delivery` and `dessert-theft` must take goods, not cash. Keep their ids.

**Data:** `BusinessState.Stock` (batches), `Orders` (open deliveries), `OrderRules`. `Ledger`: `Ingredients` stays the cost of what was used, new `Waste` for what was thrown away.

**Screen:** a `Stock` tab in `Shop`: each ingredient with a bar, days left, next delivery, and the order rule. A red mark when something will run out today.

**In the shop:** a delivery person with boxes in the morning; an empty display when there are no desserts.

**By hand:** the purchasing manager counts real stock (today the numbers are invented) and sends a real order. The pastry cook uses real flour, eggs and butter.

**Recorded by stock control:** `delivery`, `stock-count`, `written-off` (negative), `ran-out` (negative).

**Tests:** used plus thrown away plus left equals bought; the oldest batch goes first; nothing is sold without stock; with the default rules a small team loses less than 2% of guests to missing goods in 60 days away; a shop that opens again after a long pause can order.

**Trap:** time stands still while the shop is closed, so goods do not expire then either.

**Done 2026-12-28. What is different from the plan:**
- `written-off` and `ran-out` are negative activities but not rows of `Failure.All`: they follow from the rules and are not a matter of chance.
- Goods are paid when they arrive. Tests compare `Business.Worth`, which is cash and goods.
- There is a third supplier, a courier who comes in an hour and is a quarter dearer. The owner calls the courier by hand.
- A purchasing manager also gets a price about 6% better. Without it the role was not worth its wage in a full business.
- The first stock is there when the shop opens, also in an old save or after a long pause.
- Measured in 60 days away: no guest lost to missing goods; thrown away is 7 to 8% of the goods without stock control and under 2% with it.

## 2. Receipts, payments and the till

**Why.** A receipt is the unit of every real till system. One owner says over 80% of receipts are paid by card [2]. A sole trader of group 2 must use a cash register or a software one (ПРРО) [3].

**Rules**
- Every sale is a receipt: number, time, items with prices, payment, tax receipt yes or no, who served, dine in or take away, discount, refund.
- Payment by card in about 80% of sales, else cash. The card terminal takes a fee, and the money arrives the next day. Find a current fee of a Ukrainian bank and name the source.
- The cash drawer is separate from the money of the business. In the morning it gets a float; in the evening the cashier counts it, and the difference is recorded.
- Today's failures become exact: `short-change`, `fake-money` and `till-theft` change the drawer, `chargeback` needs a card receipt, `refund` points at its receipt.
- A sale without a tax receipt risks a fine: the whole price of what was sold the first time, 150% after that [3]. The till system makes them automatically; the risk is only there when the internet or power is off (phase 8).

**Data:** `Sale` and `Order` become `Receipt` with lines. Keep only the last 200 receipts and hourly totals, or the save grows too much. `CardMoneyOnTheWay`, `Drawer`.

**Do not put receipts into `ActivityBook`.** It keeps 100 activities, and one busy day has more receipts than that. Give receipts their own capped list with their own `SentId`, or make the size of the book a parameter of the package.

**Screen:** a `Receipts` tab in `Reports` with the last receipts, average receipt, share of cards, best sellers and sales by hour.

**By hand:** the cashier opens the drawer, takes both kinds of payment (both steps exist) and closes the till in the evening. The accountant checks the real report of the till.

**Recorded by the till system:** `shift-opened`, `shift-closed`, `cash-difference` (negative).

**Tests:** the sum of receipts is the sales of the day; drawer plus card money equals sales; every refund points at a receipt; money of the last day arrives after a load.

**Done 2026-12-28. What is different from the plan:**
- Receipts and the drawer are a package of their own, `3d-unity-till`. The book keeps up to 200 receipts; best sellers and sales by hour stay for 7 days.
- A tip is on the receipt but not a part of its total, so the sales of a day are totals and tips.
- A guest who runs away leaves a receipt with no payment. The loss is booked, no cash moves.
- `cash-difference` is the sum of what `short-change`, `fake-money` and `till-theft` took. It is not a failure of its own, so nothing is counted twice.
- `Receipt.Untaxed` exists and is always false: the till system sends every receipt. Phase 8 (no power) sets it, and phase 4 makes the fine.
- Discounts have a field on the receipt; phase 5 uses it.
- The wage of a cashier went from 900 to 850 and theft from the drawer is smaller, because the card fee made the first two hires not worth it.
- A save may have 100,000 characters now. It is about 89,000 after 400 days, 28,000 of them receipts.

## 3. Staff as people

**Why.** Wages are one of the two biggest costs, and people are the hardest part of a small business. Now everybody works 84 hours a week forever.

**Rules**
- A week plan: who works on which day, in the morning, evening or all day. Nobody works more than 40 hours a week without overtime pay, so a shop open every day needs a second barista. One owner says shifts over 12 hours are hard to stand, and that even two baristas need a third person or the owner as a backup [2].
- Wages are paid for shifts worked, twice a month, not every minute.
- Mood from 0 to 1: overtime, days off, a full queue all day, talks, pay against others, a manager. Low mood means more pauses, more mistakes and in the end a resignation with some days of notice.
- Skill grows with days worked and with training by a manager or by the player (`Learning` has the idea), slowly, up to 1.25. Good people ask for a raise.
- Sick days. The owner or a free colleague steps in, or the shop is slower that day.
- Hiring takes one to five days, and a new person starts slower.
- **Automatic plan:** made each week, good enough to run away from the game. The shift planner and a manager make it better. While the player is away, at most one person leaves in 30 game days, and an automatic setting "find a replacement" is on.

**Replace, do not add:** the 5% wage saving of the shift planner becomes real overtime saved. The failure `late` stays.

**Balance:** several people in one role now share the week. `Role.Limit` means people at work at the same time, and the team may be bigger. `BigTeam` counts people at work.

**Data:** in `Employee`: `Mood`, `HiredDay`, `DaysWorked`, `OvertimeHours`, `SickUntil`, `LeavingDay`. In the state: `Plan`, `WagesOwed`.

**Screen:** `Team` gets a tab with the week as a table and one button "Plan it for me". A person shows mood, growth and what they want.

**In the shop:** people come and go at the change of the shift. A tired person looks tired.

**By hand:** the manager's shift board uses the real plan and real expected guests.

**Recorded by the shift planner:** `shift-worked`, `overtime` (negative), `sick`, `resigned` (negative), `wages-paid`.

**Tests:** nobody is planned twice or while sick; wages paid equal shifts worked; a well treated team stays 120 days; a badly treated one does not; old saves put everybody into a plan automatically.

**Done 2026-12-28. What is different from the plan:**
- A day has two halves of six hours. The front (barista, cashier) is planned in halves, the other roles in whole days of eight hours. There is no separate `Plan` in the state: each `Employee` has `Shifts` (every week) and `Week` (this week, with who steps in). Overtime follows from the plan, so `OvertimeHours` is not saved.
- `DayWage` stays the wage of a full open day. Overtime is paid double.
- The shift planner saves the overtime of a normal week, and people are late less often.
- One person at the front takes the weekend and three mornings. The owner stands there the rest of the week.
- The first person for an empty place starts today, so the first steps of a new player do not wait. Everybody else needs one to five days.
- "Find a replacement" and raises are one setting, on from the start.
- Cakes last over the days off of the pastry cook, and posts are prepared before. Only an illness stops them.
- The manager's shift board asks for tomorrow's guests from the real rules.
- The wage of a barista went from 1,100 to 1,050, the daily fee of stock control from 70 to 45, and stock control now makes theft of desserts rarer: these three did not earn their price any more.
- Books: wages that are earned and not paid are a debt, so `Worth` is less by `WagesOwed`.

## 4. Taxes, contracts and bills

**Why.** These numbers are furthest from real life now.

| | Game | Real, 2026 |
| --- | --- | --- |
| Tax | 5% of sales, about 16,000 a month for a small team | Sole trader, group 2, each month: single tax up to 1,729.40, military levy 864.70, social contribution at least 1,902.34, together 4,496.44 [4] |
| Accountant | 700 a day, about 21,000 a month | Outsourced for 500 to 1,500 a month in 2025 [2] |
| Wages with one person in all 8 roles | 49% of sales | 24 to 40% (USA) [5] |

**Rules**
- The shop starts as a sole trader of group 2 with fixed monthly tax. The income limit is 7,211,598 a year [4]. Near the limit the player is warned and chooses group 3 (5% of income without VAT plus a 1% military levy: check it at the source).
- Group 2 allows at most 10 employees at the same time [4]. All places in `Catalog.Roles` together are 11 now, and phase 3 adds more people, so this limit matters.
- Payment is due by the 20th of the month. Late payment costs 20% of the sum and 0.1% a day [6].
- The employer pays a social contribution on top of wages. Check the rates before you build, and name the source.
- **Contracts for the supporting roles:** the manager, pastry cook, purchasing manager, accountant, marketing specialist and cleaner can be outsourced, half time or full time. EduDB says these roles can be combined or outsourced. Half time gives a part of the effect for a part of the price. The owner can also do such a role by hand.
- **Bills on a day:** rent, wages, taxes, software and electricity have a due date. The game pays them automatically if there is money. Late rent costs a fine too, and rent unpaid for 30 days closes the shop. So a shop can be profitable and still short of cash.
- Fines exist only for a real mistake: a late report, a receipt without a tax receipt. An accountant or the accounting software prevents them.

**Data:** `TaxGroup`, `IncomeOfTheYear`, `Bills`, `Employee.Contract`. `Ledger`: `SocialTax`, `Utilities`, `Fines` next to `Taxes`.

**Screen:** `Reports` gets a tab `Bills` with the next 30 days: what comes in, what must be paid, and the lowest point of the cash.

**By hand:** the accountant pays real bills and files a real report, and sorts real papers.

**Recorded by accounting:** `bill-paid`, `tax-paid`, `report-filed`, `late-payment` (negative), `fine` (negative).

**Tests:** each month is paid once, also when a month passes away from the game; the limit moves the shop to group 3 only once a year; the small team earns 10 to 20% of sales; no 30 day block with a loss for the owner alone.

**Trap:** law and rates change every January. These are the rates of 2026. The draft for 2027 has a military levy of 954.60 and a social contribution of at least 2,100.12 [4], so read the final numbers before you build. Keep them in one place in `Catalog` with the year in the name.

**Done 2026-12-28. What is different from the plan:**
- The rates are in `Taxes2026` of `3d-unity-business`, not in `Catalog`. Months are real since 2026-12-30. The tax of a month is paid until day 20 of the next one, also in group 3, where the law has quarters.
- At 90% of the limit the shop moves to group 3 by itself, at once. Sales above the limit cost 15%. The way back is open only when a year begins. An old save with more than 10 people starts in group 3.
- Group 2 refuses the eleventh person. Somebody from outside does not count.
- Half time does 60% of the work for half of the wage. Work from outside comes every day and does 60%.
- Fines come from sales without a receipt for the tax office (4% of sales when nobody looks after the papers) and from late reports. They count as a cost on the day of the sale. How often it happens and that it costs the whole sale once more are game numbers: no source was found for a fine of this size.
- Electricity costs 180 a day. This is a game number too.
- Wages went down with the new social tax: barista 1,050 to 950, cashier 850 to 770. Accountant, marketing specialist and purchasing manager are one person each.
- The accountant's own work pays the next bill and gives half of the forgotten sales a receipt. The papers to sort are still examples.
- Rent, wages and programs are counted at the start of each hour, not each minute: a year away has to stay quick.
- A small team keeps 16% of 12,200 a day after half a year.

## 5. Menu and prices

**Why.** Guests choose at random, so tea sells as often as latte, and there are only three prices. One owner says that coffee alone does not make a shop competitive: it needs desserts and snacks [1].

**Rules**
- Every item has its own price, popularity and time to make. Popularity depends on the hour (espresso and cappuccino in the morning, desserts in the afternoon), the weather (phase 8) and the location (phase 6).
- Guests compare the price with a normal one for the area. A little above is fine with a high rating; far above sends them away. Replace `PriceDemand` and `PriceFactors` by this, and turn the old three levels into prices on load.
- More items: filter coffee, cocoa, matcha, cold drinks, sandwiches, seasonal drinks. Each new item needs a recipe, stock and maybe equipment.
- A long menu makes service slower and more food expires. About 10 to 14 items should be best.
- Several items in one order. Combos and a happy hour as simple rules.

**Screen:** `Shop` gets a tab `Menu`: price, cost, margin, sold in the last days, on or off. The menu board in the shop shows the real menu and prices.

**By hand:** new drinks for the barista follow the steps of `Jobs`, with real times. New skills in `Learning`.

**Tests:** no price is best at both ends; every item is worth having for some shop; an item without stock is not offered; the shares of sales follow the popularity.

**Done 2026-12-28. What is different from the plan:**
- Seven things are new and off at the start: filter coffee, cocoa, matcha latte, iced latte, lemonade, a seasonal latte and a sandwich. A new thing is offered when its goods have come. What is sold out later is still asked for, and those guests are disappointed as in phase 1.
- An order is one drink and at most one dessert or sandwich. Two drinks in one order are not built.
- Popularity over the day has three parts: morning, noon and evening. The seasonal latte is popular in the first half of every 90 days until phase 8 brings a calendar.
- `PriceLevel` stays in the save as the last choice for all prices, and old saves turn it into prices.
- Combo is 10% less for the dessert or sandwich. Happy hours are 14 to 16, 20% less. Both are switches.
- More than 10 things slow the barista by 3.5% each, and up to 11 things bring more guests. The best menu has 10 to 12 things.
- A barista learns only the drinks that are on the menu.
- How much people like each drink is a game number.

## 6. Location and competitors

**Why.** The place decides more than anything else, and "Real estate" is one of the owner's subjects in EduDB.

**Rules**
- Four or five places, from an owner's description of each [1]: office district (rush in the morning and at noon, quiet weekends), housing estate (regular guests, everybody hears about mistakes), shopping centre (many people, high competition, holidays), old town (tourists, seasons, high rent), kiosk (cheap, no seats).
- Each has people on the street for each hour, kinds of guests, rent, size, the electric power it has, and competitors.
- Three kinds of guests are enough at first: in a hurry (take away, little patience), at the table (stays, buys dessert), with a laptop (takes a seat for long).
- Two or three competitors nearby with a price and a rating. They change slowly, and sometimes one opens or closes.
- Moving costs money and some days closed, and regular guests are lost.
- The player can watch a street and count people before renting, as real owners do [1].

**Old saves** get the housing estate, with numbers that keep their profit.

**In the shop:** the street, the light and the houses behind it differ by place. Use `ShopSceneBuilder`, not a new scene.

**Tests:** each location is the best for some strategy; none is a trap that a new player cannot leave; old saves earn the same as before within 5%.

**Done 2026-12-28. What is different from the plan:**
- Five places in `Business/Locations.cs`. All numbers in it are game numbers; only the character of each place has a source.
- The tab `Place` is in `Interior`, because the bar at the bottom is full.
- The kind of a guest is drawn for the queue and again for the order, so a guest with little patience is not always the one who takes the coffee away.
- A shop that moves stays open in the rules, so its costs go on, but nobody comes until the doors open. Half of the difference of the rating from 3 is lost. Regular guests come with phase 9.
- Months go from March, the first month of the game. Phase 8 gives them dates.
- The owner alone earns money in every place, also without moving. In the shopping centre it is very little.
- Competitors change once a month and one of them can close or open. Over ten years they stay about as strong as at the beginning.
- The electric power of a place is known and used in phase 8.

## 7. Equipment

**Why.** The machine is the biggest purchase. The start costs at least 5,000 dollars, 6,000 for the equipment alone [1], but the game starts with 60,000 hryvnia and the machine is free.

**Rules**
- Coffee machine, grinder, fridge, display, oven, dishwasher, till. Each has a price, quality, speed, power and wear.
- Used, new or rented. Some suppliers rent out a machine when you buy their beans.
- Wear grows with cups made. Cleaning and service slow it down. A worn machine makes worse coffee and then breaks. A repair takes one or two days and costs money; without a machine there is only tea and filter coffee.
- The machine and the grinder limit the drinks an hour, together with the baristas. A second machine only helps with a second barista.
- **Automatic service** is on by default and costs a little more than a player who plans it.

**Screen:** `Interior` becomes `Interior` and `Equipment` in two tabs.

**In the shop:** better machines look different. A broken one has a sign and smoke.

**By hand:** the barista cleans the machine in the evening; the manager calls the service.

**Recorded by stock control:** `service-done`, `broke-down` (negative), `repaired`.

**Tests:** equipment pays off in a fitting shop; no breakdown can kill a shop with one machine and little money; old saves get a used machine for free.

**Done 2026-12-28. What is different from the plan:**
- Every new shop also starts with used equipment for free. Phase 10 changes this for a harder start.
- There is one machine, not two. Machines with two or three groups make more drinks an hour, and that only helps when more people work there.
- Prices of coffee machines follow a Ukrainian shop. Life, service, repairs, speed and power are game numbers.
- Service and repairs come as a bill in the next month, so a breakdown never needs cash today.
- A machine can be rented for a price a day; it is not tied to the price of the beans.
- Each place has a limit of electric power, and big machines do not fit into a small one.
- The old one is sold for up to 30% of its price when a new one comes.
- `broke-down` is negative but not a failure of `Failure.All`: machines wear out.
- A better machine pays itself back in about nine months in a busy shop, and only after years for the owner alone.

## 8. Outside events

**Why.** Weather, seasons and power cuts decide a real month in Ukraine. One Kyiv restaurant pays about 15,000 hryvnia for ten hours of a big 85 kW generator [7]. Another uses about 8 litres of diesel an hour, and a small shop needs less.

**Rules**
- A calendar with months: now there is only a day number. Day 1 is a fixed date, and a week starts on Monday as now.
- Weather by season, known one day before. It changes how many people come, what they drink and how long they sit. A summer terrace when the location allows it.
- Holidays and school breaks, by location.
- Power cuts with a plan known in the morning. Without power there is no espresso, and the fridge warms up slowly. Answers: a battery, a small generator with fuel, a gas burner and filter coffee, or closing for some hours.
- Rarer things: no water, a street festival, a food blogger, an inspection, a price jump for beans.
- **Be careful with the war.** Show power cuts as a fact of business. Ask the owner before anything goes further (air raid alerts, a curfew).

**Data:** everything follows from the day number and the seed of the shop. Do not save a forecast.

**Screen:** the clock card shows the date, the weather and the next event.

**In the shop:** rain, snow, a dark room with lamps, the sound of a generator.

**Tests:** a year has all seasons; a shop without a battery survives a bad month; the owner alone too; the same day gives the same weather after a load.

**Done 2026-12-28. What is different from the plan:**
- The game begins on Monday, 1 March 2027. Months have 30 days and the year 12 months, as in the bills, so holidays have fixed dates in this calendar.
- Each shop has a `Seed`: two shops do not share the same weather. Nothing about the days is saved.
- Without a backup the doors close for the hours without power, and the queue goes home. That is the automatic answer, and a small shop survives every winter with it.
- The backup is an eighth kind of equipment: gas burner and candles (tea and filter coffee, only cash), battery (a small machine for three hours), small generator (all machines up to 5 kW, 130 hryvnia an hour for fuel).
- The shopping centre has its own generators and no cuts. A bad day of rain brings people there.
- The terrace is paid once for each place. It opens by itself on warm dry days from April to September.
- One of rain, wind and heat was enough: there is no storm.
- `power-cut`, `no-water` and `blogger` are recorded by the till, `inspection` by the accounting, `beans-jump` by stock control.
- A shop now closes for debt only after a bad week, not after one bad day.
- Temperatures are close to a normal year in the middle of Ukraine. The chances of rain, power cuts and visits are game numbers.

## 9. Regular guests

**Why.** A shop in a housing estate lives from people who come every day. Now every guest is new.

**Rules**
- Up to 40 regulars with a name, a favourite drink, usual hours, a budget and trust from 0 to 1. Everybody else stays a number.
- Trust grows with fast service, the right drink, a clean room and the same barista. It drops with waiting, a mistake, a sold out favourite or a price jump. At 0 the person leaves for a competitor.
- A happy regular brings a friend. This replaces a part of the effect of the rating on demand.
- A loyalty program knows the regulars: it shows who has not come for a week and can invite them.
- Reviews of a regular carry their name and tell about real visits.

**Screen:** a tab `Guests` in `Page`.

**In the shop:** a regular says hello, and has the same clothes each time.

**By hand:** the barista learns the usual order of a regular: "The usual?" is a step with a right answer.

**Recorded by loyalty cards:** `guest-joined`, `points-used`, `guest-lost` (negative).

**Tests:** good service grows regulars, bad service loses them; the list has a cap; no real person's name or data anywhere.

**Done 2026-12-28. What is different from the plan:**
- 48 invented first names, all different from those of the team. No surnames.
- A regular visit is mostly instead of a stranger, so the shop does not get twice as many guests. The rating itself counts a little less.
- Trust comes slowly and goes quickly. It moves towards how the visits feel: waiting, coffee and a clean room. The same barista helps a little.
- Somebody with little trust comes seldom, and is gone after two weeks without a visit. A price that jumps by 40% hurts most.
- The program for loyalty cards invites by itself after ten days without a visit. In `Page`, then `Guests`, the player can do it after a week.
- The tenth coffee is really free now, and `points-used` says who got it.
- After a move only friends of the shop come along.
- "The usual?" is asked from the second time on that the player makes a drink for a regular.
- A save leaves out empty fields of activities and reviews, to stay under 100,000 characters.

## 10. Goals, loans and a second shop

**Why.** Now there is no aim after the first weeks. A real owner has a plan, a debt and a date by which it must work.

**Rules**
- A start with a choice: own savings, a loan or a partner. Prices of the start get close to real ones (phase 7).
- A business plan before the opening: the player guesses guests, average receipt and costs. The game shows the break-even point, and later plan against fact.
- A loan with a rate, a monthly payment and a check by the bank. Missed payments lower the trust of the bank. Look up current rates, and name the source.
- Goals by stage: first profitable month, loan paid back, investment returned (real owners say up to 24 months [1]), rating 4.5, second shop.
- **A second shop** as a whole second `BusinessState` with a shared account, not a multiplier. The player is in one shop at a time, a manager runs the other. Do this last. It touches the save (`BusinessSave` payload version 2), time away (twice the work in the same 20 seconds) and every screen.
- An easy, a normal and a hard start. "Hard" is close to the real numbers.

**Tests:** the loan is paid exactly once a month; every start can be won and none is won by waiting; both shops give the same numbers away and watched.

**Done 2026-12-28. What is different from the plan:**

- `Business/Finance.cs` has the start, the plan, the loan, the partner and the goals. `Business/Company.cs` has the two shops. The screens are the start message and `Reports`, then `Goals`.
- **Start:** three sources of money and three levels. The easy start with savings is exactly the one of before. Normal costs 60 000 and hard 200 000 on the day of the opening. Hard is close to the lower end of real numbers, not to the average.
- **Loan:** 7% a year when the bank trusts you, 13% otherwise, after the state program of affordable loans 5-7-9% (https://minfin.com.ua/ua/credits/business/5-7-9/, read on 2026-12-28). 24 equal payments, a bill once a month. A late payment costs 2% and trust. The limit follows the sales of the last month.
- **Partner:** gets 30% of the profit of each month, and leaves for 1.5 times the money. Game numbers without a source.
- **Goals** belong to the first shop. A test plays all nine starts: a sensible owner wins after 7 to 15 months, and nobody wins by waiting.
- **Two shops:** each runs with its own copy of the account, and once a day of the company the copies become one. So the shops never wait for each other, and any way to cut the time gives the same. Without a manager, a shop where the owner is not works slower.
- The second shop costs 120 000 and the price of the place. It needs a month with a profit, a manager in the first shop, and money that is not promised to anybody. Both shops use tax group 3.
- A year of two shops with full teams takes about 9 seconds in .NET. Time away longer than 30 days uses two threads.
- The save has payload version 2. A save of version 1 becomes a company with one shop. The limit of 100 000 characters is for each shop.
- **A mistake of phase 3 is fixed here:** when there was not enough cash for all wages, nothing was paid, and the debt grew without an end while the shop went on. Now people get what is there.
- Not done: the other shop has no picture on the screen, only its numbers, and people cannot move from one shop to the other.

---

## Interiors from VRoom

The shop is loaded from a [VRoom](https://github.com/IT-Kamianets/VRoom) project by its id. Templates and rooms of players go the same way.

**Decisions of the owner (2026-12-28):** loading again works like the first time; a room without a till or a machine opens and goes bankrupt by itself; the three interiors of the game stay until the templates exist, then the templates replace them; the VRoom developer makes a small, a medium and a big template.

**Done:**

- `Interior`, then `VRoom`: paste a link or an id, see seats, appeal, price and what is missing, buy, and update after a change in VRoom.
- The room is turned so its entrance looks at the street. Guests, team, all eight roles, the colleague and the page work in it. Ways are found around the furniture.
- Project, catalog and models are kept on the device. Without a network and without a copy the empty room stands in, and the business goes on.
- Numbers: price 9,000 + 1,800 for each seat, appeal 0.85 to 1.35 from seats and decoration, comfort from space for each seat and decoration. An update is free.

**Open:**

1. VRoom has to let the game read a shared project without a login. Real projects were not tested: only sample rooms (`Assets/Tests/Rooms~`) and real models of the catalog.
2. The models with `coffee:` tags and the three templates. Their ids go into `RoomLibrary.Templates`; an empty id is not shown.
3. Owner: is an update free also when it adds seats? Default: yes.
4. Not tested on a phone. There the small model files are used.

**Traps:** a full catalog model has 5 to 7 MB, so a room with 13 different ones loads 74 MB the first time. What hangs on a wall that is cut low for the camera stays in the air. The catalog has no till and no machine yet, so a room made today earns nothing.

---

## Waiter Cloud

**Decision of the owner (2026-12-29):** the game has one program, [Waiter Cloud](https://waiter.cloud) of Web Art Work, with its own logo, description and prices. The game has its own small versions of the daily screens, only the important part.

**Decision of the owner (2026-12-29), devices:** the work of a role stands on a device in the shop, to show why software matters. The manager has the shop controls on the tablet, the owner has the reports, both have the alerts, everybody has the page. The player can also be the owner or a client. The manager and the owner have a tablet, everybody else a phone.

**Done:** one item in `Software` with the three plans of the site (read on 2026-12-29).

| Plan | A month | Parts of the game |
| --- | --- | --- |
| Free | 0 | Online orders. No till: the shop works, but slowly and without records |
| Start | 690 | Till, shifts, loyalty |
| Pro | 1,290 | Stock, accounting |

- There is no price for buying any more, only the fee of the month, paid ahead. Each shop pays its own plan.
- An old save with stock control or accounting gets Pro, every other one with a till gets Start.
- Online orders and loyalty are now in every open shop, so they bring 4% and 3% more guests instead of 15% and 10%. The usual sales of a small team are 12,600 hryvnias a day, a little over the 12,500 of before.
- The planning of the week is not on the site yet. The game puts it into Start, next to the shifts of the till.

**Done, devices:**

- Order screen of the barista, till of the cashier, recipe tablet of the pastry cook, watch of the cleaner, tablets for the manager and the owner, phones for the others. The order screen turns to whoever works, because the places of a barista are three metres apart.
- `Shop`, `Reports` and `Alerts` left the bar at the bottom. `Work` turns red when a tablet needs a look.
- The second tab of `Software` says that more programs are coming.
- The client is served by the team, waits with real patience and can leave with nothing. The review uses the same weights as the reviews of other guests, without the luck.
- New package `3d-unity-devices`, and `3d-unity-work` 0.2.0 with the steps `Choose` and `Watch`.

**Decision of the owner (2026-12-29), ways to order:** a guest in the queue chooses when they speak with the cashier, not before. A guest can also order from the phone (now or for a time, taken from a shelf at the bar without the queue) or at a table (QR code or waiter), here or to go. The owner switches each way on or off. The words of a guest stand over their head, the till is a real page with buttons, and the team suggests something more. A waiter was missing and is a role now.

**Done, ways to order:**

- Three ways for the client, seven switches of the owner (`Service` on the tablet), the shelf at the bar, QR cards, kept tables, one package to go, a button that calls the waiter.
- The till of the cashier and the phone of the waiter have the same page (`TillPad`). A wrong order costs quality, a suggestion that suits is taken more often.
- The waiter: one at a time, 700 a day. Guests at tables take a dessert more often and tables get clean sooner. EduDB has no waiter for a coffee shop, so duty and subjects are our own.
- `3d-unity-work` has the step `Enter`: the player enters things from a list, and all of them must be right.

**Not done:** guests of the crowd still all stand in the queue. The ways to order change how many come, but only the player walks to the shelf or orders at a table.

**Traps:** the player in the queue is a person without a body (`PersonView.Unseen`), so other people keep their places. `Spot.Queue` and `Spot.Pickup` are made by `RolePlay` and exist in no room.

**Decision of the owner (2026-12-30), devices show the business and people explain the work:**

1. Waiter Cloud is a CRM. Steps of the work are useless there. A colleague says them while you are new, or you think them yourself. Recipes (what goes into an item) may help and are an app.
2. The order screen is fixed over the coffee machine. It says what to make and where to put it: 1 the queue, 2 online orders, 3 a table. With a waiter, orders for tables go to place 2.
3. The pastry cook bakes nothing in the shop: fills croissants, cuts cakes, fills ice cream, and can work part time. Without one the barista cuts.
4. A chef cooks for guests at the tables. Some coffee shops have a full kitchen.
5. Purchasing is not a must: the manager or the owner orders in the program.

**Done, 2026-12-30:** all five. A guest chooses the way to order in a thought, and the phone comes out only to order. Counting stock, sorting bills and writing posts are pages of the app. `Stock` is an app of its own for the manager, the owner and the purchasing manager. Wage (1,500 a day), price of a dish (240) and the share of guests who eat are game numbers without a source, set so that a chef pays off in a full shop. Ask a real cafe.

**Open:** dishes are one line of the menu with one price. Ice cream and cakes are one line too.

**Open:** pressing real buttons on the till and the order screen instead of near them. The website of the game still describes the programs of version 0.1.0: change it with the next release.

---

## Like a real owner

**Decisions of the owner (2026-12-29):**

1. A plan is paid for a month. A dearer one works at once until the end of the month, a cheaper or the free one begins after it.
2. Looking at an interior and building it are two phases, also for a change of a VRoom room. A change costs money and closes the shop while workers build, and the page can tell about it.
3. A brand makes the shop popular. Until then fewer people come and money is spent. Below zero the shop needs investors, who get a part of it, or own money of the owner, who keeps it.
4. VRoom is the first tab of the interior. A second maker of interiors comes later. Interior, place and equipment stay.
5. The page is on the phone or tablet of every role, not in the bar.
6. The brand is on the devices of the owner, the manager and the marketing specialist, not in the bar.
7. IT Kamianets (https://itkamianets.com) is the second program and has its own tab in the team, like VRoom in the interior. People are hired from its list of employees; businesses and jobs are described in the software.

**Done:** all seven. `Subscription`, `Renovation`, `Brand` and `Investors` in `Business/`; `WorksCard`, `BrandPanel` and `InvestorsPanel` in `Screens/`; `WorksView` and `BrandView` in `Shop/`.

- Days of work: 2 and one for every 8 seats, one day less for furniture that is owned, never more than 6. Workers cost 1,800 a day, bringing old furniture back 10% of its price. All are game numbers.
- Guests: 80% of the usual in a shop nobody knows, 122% in one that everybody knows. An old save starts as a shop that is known as usual.
- Two people hired on the first day pay off in two months instead of one, because few guests come at first.

**Traps:** a day begins with the first minute, so works and plans change there and not at the end of the day before. The room of VRoom that is in use is loaded in the version of the save; without its copy on the device the newest one comes.

**Open:** what the businesses and jobs of EduDB will do in the game, and the second maker of interiors.

---

## Posts, dates, CRM

**Decisions of the owner (2026-12-30):**

1. The game never writes that a post brings more visitors. It works behind. Too many posts hurt, posts are planned for the next days, and half a week of a specialist is enough for one shop.
2. Days are normal dates (30/12/2026). The game begins on the date the player starts it.
3. `Software` is called `CRM`, and the service that finds people is not in it. It stays the first tab of the team.
   Changed on 2026-12-30: that service is EduDB (https://edudb.webart.work) instead of IT Kamianets, with the same logic. Old saves go on with EduDB.
4. The player can add things of their own to the menu; the common ones stay.
5. The screens of the devices look like the real Waiter Cloud.

**Done:** all five. `PostPlan`, `Calendar` and `OwnItems` in `Business/`; `PostsPanel`, `DashboardPanel`, `MenuPanel` and `CrmLook` in `Screens/`.

- Four posts a week by default. Articles for small shops say three to five a week, steady, prepared once a week. That more than five costs followers is a number of the game: no article gives a limit.
- An old save keeps its number of days; the date of its today becomes the date of the device.
- The font of Waiter Cloud (Poppins) is not used: it has no Ukrainian letters.

**Trap:** an own drink needs a barista who knows the common one (`Like`), and a menu can hold only own drinks.

---

## Software of other teams

**Decision of the owner (2026-12-30):** more software will come, written by other developers, and players pick which one they use. Each product has its own folder, so that a new team copies a similar one, changes it and opens a pull request.

**Done:** the folder `Assets/Scripts/Software` with three kinds (CRM, rooms, people), a list to choose from as soon as there are two of a kind, own pages and colours for a CRM, tests that every software must pass, and a page for developers on the website in both languages.

**Open:** software of a fourth kind (for example delivery or accounting alone) needs a contract of its own first.

## Real models on the street

**Decision of the owner (2026-12-30):** everything outside the shop gets realistic models. Inside the shop nothing changes.

**Done:** every building, car, lamp, train, bus stop, playground, flower box, pavement sign and terrace table, 16 models from Meshy, and five trees and plants made from our old models. `StreetModels` puts a model from `Assets/Models/Street` into the scene: a shape (`id.glb`), its colours (`id.jpg`) and its small bumps (`id-normal.jpg`, not for plants). A car in another colour is only another picture. Pictures are at most 2048 pixels, 1024 on phones.

**Grass:** `ShopSceneBuilder.Grass.cs` makes the lawns behind and beside the shop: ground with a drawn picture, squares of short blades, and taller tufts between them. Snow lies thin and in patches there, so the lawns are green in winter too (owner, 2026-12-30). A VRoom room hides the grass that would grow in it.

**Look at it:** the photo tour with `-streets` takes the same ten pictures of every street, so a new model can be compared with what stood there before.

**Open:** publishing the models in Assetra, and the speed on a real phone.

## After the ten phases: real software

The programs in the game stand for real ones. The first possible step needs only phases 1 and 2.

- **Where it connects:** `IActivitySink` and `Outbox` in `Packages/com.itkamianets.3d-unity-journal`. An adapter reads and sends; it never changes the business.
- **Candidate: Poster**, a till and stock system for Ukrainian cafes. Its webhooks report changes *out of* Poster [8]:

| In the game | Object in Poster webhooks |
| --- | --- |
| Receipt | `transaction`, `closed_transaction` |
| Stock and delivery | `stock`, `supply` |
| Ingredients, drinks and recipes | `ingredient`, `dish`, `product` |
| Opening and closing the till, cash difference | `cash_shift_transaction` |
| Bills, taxes, wages | `book_transaction` |
| Online order | `incoming_order` |
| Regular guest, loyalty | `client`, `client_payed_sum` |

- **Not checked yet:** which methods of Poster *write* receipts, deliveries and write-offs, their limits, the price, and whether a test account may be filled with simulated data. Read https://dev.joinposter.com first.
- **Never send simulated sales to a real tax register** (ПРРО) or to the account of a real cafe. Use a test account that the owner of the project made.
- **No secret goes into the game.** A key inside of a player that people download is public. The adapter talks to our back end, and the back end holds the keys. Its contract is in `api/AGENTS.md` of the workspace.
- Time runs 60 times faster in the game. Decide which date an activity gets in the real software before anything is sent.
- The outbox can deliver twice. Use the id of the activity, and add the id of the shop: ids start again in a new business.

## Decisions for the owner

Until there is an answer, build the default.

1. Which real software comes first? Decided on 2026-12-29: Waiter Cloud.
2. May the game get harder and closer to real start costs? Default: yes, for new games only, with an easy start as it is now.
3. Power cuts yes, and nothing else about the war? Default: yes, and with a switch in the menu to turn them off.
4. Are laws and taxes only Ukrainian? Default: yes, of the current year, in one place.
5. How often should things go wrong? Now failures cost 3 to 8% of sales. That is a guess. Default: keep it until a real cafe gives numbers.
6. One version after each phase, or one after several? Default: a test build after each phase, a release only when the owner asks.

## Sources

Read on 2026-12-28. Check numbers again before you use them, and prefer Ukrainian sources.

1. Interview with a co-owner of Ukrainian coffee shops about the cost of opening, 2024: https://kosht.media/uiavlennia-i-realnist-skilky-koshtuie-zapusk-kav-iarni-i-na-shcho-zvertaty-uvahu/
2. The same owner about rooms, people and accounting, 2025: https://kosht.media/yak-pratsiuie-kav-iarnia-rozbir-pro-prymishchennia-personal-i-bukhhalteriiu-z-keruiuchym-partnerom-escobar/
3. Who must use a cash register in 2026: https://thepage.ua/ua/news/kasovi-aparati-dlya-fop-u-2026-roci-pravila-zastosuvannya-rro-ta-shtrafi
4. Single tax in 2026: groups, limits and payments: https://news.dtkt.ua/simple/individual-single-tax/115165-jedinii-podatok-u-2026-roci-vibir-grupi-umovi-limiti-podatki-ta-zvitnist
5. Cost shares of coffee shops (USA): https://pos.toasttab.com/blog/on-the-line/how-much-do-coffee-shops-make
6. Taxes of a sole trader in 2026 and fines for late payment: https://fakty.com.ua/ua/ukraine/ekonomika/20260721-podatky-dlya-fop-2026-komu-ta-skilky-platyty/amp/
7. A day on a generator in Kyiv: https://thepage.ua/ua/news/skilki-koshtuye-den-roboti-zakladu-na-generatori
8. Poster webhooks: https://dev.joinposter.com/ua/docs/web/webhooks
9. Roles of a coffee shop: https://edudb.webart.work/business/coffee-shop

Rules without a source are game design, not facts. The 15% guideline for rent and the fee for card payments have no checked source here yet.
