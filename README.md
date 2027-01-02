# Coffee Shop Business Simulator

Run your own coffee shop: choose an interior, buy software, hire a team and watch the money come in. The business keeps running while the game is closed; when you open it again, all the time that passed is calculated.

- Website and downloads: https://coffee-shop.webart.work
- Releases: https://github.com/WebArtWork/coffee-shop.webart.work/releases
- The business it is based on: https://edudb.webart.work/business/coffee-shop

Single player, for Windows and Android. Built with Unity 6000.7 on the [IT Kamianets 3D Engine](https://3d.itkamianets.com).

## How it plays

1. Choose an interior: Cozy Corner, City Loft or Green Garden, or open your own room from VRoom by its project id (`Interior`, then `VRoom`).
2. Choose a plan of [Waiter Cloud](https://waiter.cloud), the software of Web Art Work: Start (690 hryvnias a month) has the till, and nobody can pay without it.
3. Open the door. You work alone at first: at the till and at the coffee machine.
4. Hire people when the queue gets long. The roles, their duties and the subjects they learn come from EduDB: barista, cashier, manager, pastry cook, purchasing manager, accountant, marketing specialist and cleaner. We added the waiter and the chef, because many coffee shops have them and EduDB does not list them yet.
5. Take the plan Pro (1,290 a month) when the shop grows: it adds stock, money and reports with tax records.
6. Work in the shop yourself: press Work, choose any of the ten roles and do its job in first person. Or go in as the owner, or as a client.
7. Close the game. The shop goes on without you, with the same rules as when you watch.

**Guests do not wait for ever.** Each one has their own patience. If you stand still in a shift, or somebody of the team sits in the phone, guests leave, and bad reviews name the person they are about. Talk to that person, or let them go. Good service brings good reviews.

**The shop has its own page** (press Page): your posts with the photos you took, followers and likes, and what guests write. You can answer each review. It lives only inside the game.

**Posts are planned.** `Posts` on the tablets of the manager and the owner and on the phone of the marketing specialist shows the next ten days. A post goes out at 10:00 of its day; move it, post it now or throw it away. The specialist makes four a week by default, as much as advice for small shops says ([Buffer](https://buffer.com/resources/social-media-frequency-guide/) and [Shopify](https://www.shopify.com/blog/how-often-post-instagram): three to five a week). More than five a week tires the followers. A single shop needs only a few hours of this work a week, so half a week of a specialist is enough.

A new player is not alone. The person you hired for the role (or a trainer) shows the first task, then tells you what to do, then only checks. After ten good lattes you make a latte by heart: no colleague and no markers. Every drink and dessert is learned by itself.

**Everybody has a device with Waiter Cloud.** It shows what the business needs: what to make, where to put it, what is missing. How to do it is never written there. While you learn, a colleague tells you, and later you know it yourself:

| Who | Device | What it shows |
| --- | --- | --- |
| Barista | The order screen over the coffee machine | What to make now and where to put it: the queue, online orders or a table |
| Cashier | The till beside the guest | The order, the payment and the queue |
| Pastry cook | The tablet on the wall | What the display needs next and how much is in stock |
| Chef | The screen in the kitchen | What to cook now, for which table |
| Waiter | A phone | The tables: who calls, who has ordered |
| Cleaner | A watch | An arrow to the next place and how far it is |
| Manager | A tablet | The shop in numbers and who needs help, with the apps Dashboard, Shop (doors, menu), Stock, Brand, Posts, Alerts and Page |
| Owner | A tablet | The day in numbers, with the apps Dashboard, Reports, Stock, Brand, Posts, Alerts, Service and Page |
| Everybody else | A phone | Their part: stock, bills or posts |

The barista, the pastry cook and the chef have the app Recipes: what goes into each item.

Every role can take out the phone or the tablet (its button, or V) and look at the page of the shop. Only the owner sees the reports. From above, open the two tablets with `Tablet` next to Manager and Owner in `Work`.

**Come as a client** to test your own shop, in one of three ways: stand in the queue and tell the cashier what you want, order from the phone for a time and take it from the shelf at the bar, or sit down, scan the QR code or call the waiter. Drink it at your table or take it with you in one package. Then your phone shows an honest review: the waiting, the coffee, how clean it is and the room. It is only for you and does not change the rating.

| Role | What you do | What it brings |
| --- | --- | --- |
| Barista | Take a cup, grind, pull, steam and hand over | The sale and a tip |
| Cashier | Enter the order, add it up, take the card or give change, count the drawer in the last hour | The sale and a tip, fewer mistakes with cash the next day |
| Manager | Listen to a guest or a colleague, answer, fix the problem | Rating |
| Pastry cook | Fill croissants, cut cakes, fill ice cream, keep the display full. Half a day is enough | Cheaper desserts, more dessert sales |
| Chef | Cook omelettes, pancakes and waffles for guests at the tables | Hot dishes on the menu |
| Purchasing manager (not a must: the manager or the owner can order) | Count the real stock, choose the best offer | A real order of what is missing, cheaper, and less waste for a while |
| Accountant | Take the papers, sort them, work out the profit | The next bill is paid, fewer fines for a while |
| Marketing specialist | Photograph the shop, write a post and plan it | A page with a steady rhythm |
| Cleaner | Choose a safe product, mop, wipe a table | A cleaner shop |

One real second is one minute in the shop. A business day lasts 12 and a half real minutes. Closing the shop (not the game) stops the clock.

**Controls:** drag or W A S D to move, mouse wheel or pinch to zoom, Esc for the menu. In a role: W A S D and the mouse to walk and look, E or the left button to work (hold it to mix and mop), V for the phone or the tablet, Esc for a break. On a phone: the stick, a drag to look, and the button.

## What goes wrong

Every shop loses some money. Good people, a manager and the right plan make it less, and each part of Waiter Cloud records its failures as negative activities (`Alerts` on the tablets of the manager and the owner). Stock and accounting come with Pro. Without them the money is still gone, and nobody knows why.

| Part | Records |
| --- | --- |
| Till system | A guest left without paying, money back for a bad drink, too much change given, a drawer that does not match in the evening |
| Stock control | Desserts stolen, milk spoiled, a delivery that was too small, broken cups, goods out of date, what sold out |
| Accounting | Money stolen from the till, a fake banknote, a payment the bank took back |
| Shift planner | Somebody came late |
| Loyalty cards | A free coffee taken twice |
| Online orders | An order nobody picked up |

At closing time the program also records the normal day: sales, ingredients, taxes, wages, deliveries, a count of the stock, and when the till was opened and closed. The owner can ask for some of the money back, or talk to the person. How often things go wrong and what they cost are game numbers, not statistics.

**For the next version:** real software connects through `IActivitySink` of [3d-unity-journal](https://github.com/IT-Kamianets/3d-unity-journal). Every activity has a stable id, a program, an amount and a person, and the outbox repeats what did not arrive. Nothing is sent anywhere yet.

## Goods

Every drink and dessert has a recipe: an espresso is 18 g of beans and one cup. The goods are real: they are bought, they wait on the shelf with a date, the oldest is used first, and what is out of date is thrown away at night. What is sold out cannot be sold: the guest takes something else or leaves.

Goods are ordered by themselves, a little too much. On the tablet of the manager, in the app `Stock`, you see how many days each one lasts and what is on its way, and you can set your own rule, choose the supplier, or call a courier who comes in an hour for a quarter more. Stock control and a purchasing manager order better, so less is thrown away.

Prices, dates and pack sizes are game numbers close to a wholesale shop, not a price list.

## Receipts and money

Every sale is a receipt with its lines, the payment and the person who served. Four of five guests pay by card ([an owner of coffee shops](https://kosht.media/yak-pratsiuie-kav-iarnia-rozbir-pro-prymishchennia-personal-i-bukhhalteriiu-z-keruiuchym-partnerom-escobar/)). The bank keeps 1.3% ([monobank](https://www.monobank.ua/acquiring), read on 2026-12-28) and sends the rest the next morning. Cash lies in the drawer, which starts with 1,000 hryvnia of change and is counted in the evening. The last receipts, the average receipt, best sellers and sales by hour are on the tablet of the owner, in `Reports`, then `Receipts`.

## The team

People work in shifts: baristas and cashiers in the morning or in the evening, the others a working day of eight hours, five days a week. Two people share one place over the week, and where nobody is planned you stand yourself. Above 40 hours a week every hour is paid twice, as the Labour Code of Ukraine says. Wages are paid twice a month.

Everybody has a mood. Days off, fair pay, a manager and a talk make it better; long weeks and guests who leave make it worse. Unhappy people make more mistakes, look tired, and in the end leave with two weeks of notice. People grow with every day at work, and then ask for more money. Sometimes somebody is ill.

The plan is made by itself every Monday, a colleague steps in for the ill, raises are given and who leaves is replaced. In `Team`, then `Week`, you can do all of that yourself.

## Menu, place and machines

- **Menu.** 13 drinks, desserts and sandwiches, each with its own price. Guests choose by taste, the hour, the season, the weather and the price. A combo and cheap hours are on the tablet of the manager, in `Shop`, then `Menu`. Add up to 8 things of your own there: a name, the common one it is made like, something added (syrup, more coffee, more milk) and a price.
- **Place.** Five places with their own rent, hours, guests and competitors: a housing estate, an office district, a shopping centre, an old town and a kiosk at the station.
- **Machines.** Used and new machines, with wear, service and breakdowns. A machine that is cleaned every evening lives twice as long.
- **Outside.** The game begins on the date of the day you start it. From there the days have real dates and real months, they only pass faster. There are seasons, holidays, festivals, days without water and power cuts, which can be turned off in the menu. A gas burner, a battery or a generator helps.
- **Regular guests.** Up to 40 people with invented names, a favourite drink and trust. Good service makes them bring friends, bad service sends them to a competitor. The page on a phone or tablet, then `Guests`.
- **Start, goals and a second shop.** Own savings, a loan or a partner, and an easy, normal or hard start. A plan against the fact, five goals, and a second shop with the same account. `Reports`, then `Goals`.

## Interior, brand and money

- **Interior.** First look at it, with the price and the days it takes. Then order the work: the first room of a new shop is ready at once; later two workers build for 1 to 6 days, the doors are closed, rent and wages go on, and the page can tell about it. VRoom comes first: a room you drew yourself.
- **Brand.** Few people know a new shop. A rating, a page, a name with a logo, a sign, uniforms, printed cups and campaigns make it known, and more guests come. `Brand` is on the tablets of the owner and the manager and on the phone of the marketing specialist.
- **Program.** A plan of Waiter Cloud is paid a month ahead. A better one works at once for the difference, a cheaper one begins after the paid month. The free plan has no till.
- **When money runs out.** Put in your own money and keep the whole shop, or take an investor, who gets a part of the profit. `Reports`, then `Investors`.

## Taxes and bills

The owner is a sole trader. All rates are those of Ukraine in 2026, in one file: `Taxes2026.cs` of [3d-unity-business](https://github.com/IT-Kamianets/3d-unity-business). The law changes every January.

| What | How much |
| --- | --- |
| Group 2, up to 7,211,598 hryvnia a year and 10 people | 4,496.44 a month: single tax, military levy, social contribution ([source](https://news.dtkt.ua/simple/individual-single-tax/115165-jedinii-podatok-u-2026-roci-vibir-grupi-umovi-limiti-podatki-ta-zvitnist)) |
| Group 3, up to 10,091,049 a year | 5% and 1% of all sales, and the social contribution ([source](https://news.dtkt.ua/simple/individual-single-tax/106545-jedinii-podatok-u-2026-roci-vibir-grupi-umovi-limiti-podatki-ta-zvitnist)) |
| Wages | 22% more for the social contribution |
| A tax that is late | 20%, and 0.1% a day ([source](https://fakty.com.ua/ua/ukraine/ekonomika/20260721-podatky-dlya-fop-2026-komu-ta-skilky-platyty/amp/)) |
| A report that is late | 340 hryvnia ([source](https://cv.tax.gov.ua/data/material/000/899/1039649/Buklet_shtraf_FOP.pdf)) |

Rent, electricity and taxes of a month are paid in the next one, by themselves when there is money. So a shop can earn well and still be short of cash. `Reports`, then `Bills` shows the next 30 days and the lowest point. Rent that is not paid for 30 days closes the shop.

A manager, pastry cook, purchasing manager, accountant, marketing specialist or cleaner can work full time, half time, or for a company from outside. The price of electricity, of work from outside and of a sale without a receipt for the tax office are game numbers.

## Ways to order

The owner switches each of them on or off, under Service on the tablet:

- **Orders from the phone**, also **for a time**: taken from the shelf at the bar, without the queue.
- **QR codes on the tables** and **a button that calls the waiter**.
- **Keeping a table** for a guest who orders from the phone, and **orders to go**.
- **Suggesting** a dessert or a sandwich. The team sells more with it.

At the till the words of the guest stand over their head, and the till has a real button for everything on the menu. Enter what the guest said, then suggest what suits them.

## How long things take

The green part of a bar is the time a real coffee shop needs. The game runs work at the counter 2.75 times faster, and waiting for tea or the oven much faster.

| Work | Real time | In the game |
| --- | --- | --- |
| Espresso, 18 g in and 36 g out | 25-30 s ([Clive Coffee](https://clivecoffee.com), [Home-Barista](https://www.home-barista.com)) | 10 s |
| Milk for a flat white, latte, cappuccino | 15-19, 20-24, 25-30 s (15 to 30 s to 60-65 °C, [Clive Coffee](https://clivecoffee.com)) | 6, 8, 10 s |
| Black tea | 3-5 min ([Healthline](https://www.healthline.com)) | 10 s |
| Contactless payment | 8-16 s ([Fraser Institute](https://www.fraserinstitute.org)) | 4 s |

Grinding (8-11 s), hot water, warming six frozen croissants (5-7 min), filling and cutting, ice cream, omelettes (4-6 min), pancakes (8-11 min), waffles (5-7 min), counting the drawer (3 min), listening, orders, papers and cleaning are our own estimates. All numbers are in `Assets/Scripts/Play/Timings.cs`.

## What comes next

The plan is in [roadmap.md](roadmap.md). After its ten phases comes real software.

## Add your software

Waiter Cloud, VRoom and EduDB are real products, and yours can be the next one players choose. Each has its own folder in `Assets/Scripts/Software`. Copy the one most like yours and follow [the guide for developers](https://coffee-shop.webart.work/en/developers/) ([українською](https://coffee-shop.webart.work/developers/)).

## Open the project

Unity **6000.7.1f1** with Android Build Support for the APK. Open the folder in Unity Hub, then open `Assets/Scenes/Main.unity` and press Play. The scene is made by code: `Coffee Shop > Build Scene`.

Rules, structure and the release steps are in [AGENTS.md](AGENTS.md).
