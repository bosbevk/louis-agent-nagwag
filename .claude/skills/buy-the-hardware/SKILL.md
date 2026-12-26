---
name: buy-the-hardware
description: Prices Nagwag hardware without placing orders. Use when asked to check South African parts, availability and delivered cost. Holds the checks, evidence and handover.
---

# Buy the hardware

Check South African parts, availability and delivered cost. Record the result in the existing part write-up.

1. Louis buys. Never place an order or request credentials.
2. Keep unknown price, availability and compatibility explicit.
3. **A part is bought only from a South African shop whose site is on a `.co.za`, `.net.za` or `.org.za` domain, or
   Takealot, or RS South Africa** ([decision record 0001][n0001]; Louis, 2026-12-20: "no RS only .co.za domains",
   "no DigiKey"; 2026-12-21: ".net.za is fine", "takealot is also fine I see they have", "we can also look for parts at
   za.rs", and "yes to both, finish unattended"; 2026-12-23: "Allow every .org.za shop"). RS South Africa
   (za.rs-online.com) is allowed by name, only for a part that ships from stock in South Africa; the 2026-12-20 "no RS"
   is replaced. DigiKey South Africa (digikey.co.za) stays out: a site that ships from overseas is out on any domain,
   since the domain alone isn't enough and where the shop ships from counts too. A part no such shop stocks is missing,
   and the design changes before anything is priced.
4. A price or a stock count taken from a search engine's copy or summary of a page, not read on the shop's own site
   that day, is marked "confirm live".

## Steps

1. Read the current maker drawings and package contents online. Check revision, connector, dimensions and ratings against the build.
2. Reconcile owned items with required quantities, including cables, storage, power and tools. Distinguish spares from requirements.
3. Open each South African supplier page that day. Link the exact item and record date, stock wording, VAT basis, lead time, delivery and returns.
   Save beside each price the shop's own description (package, kind, tolerance, voltage).
   Record the date and page of each closing date, and read it again on the day of the order. Beside a shop's last
   sending day, write how long each way of paying takes to clear, with the date of the shop's post.
4. Anything crimped gets a wire-by-wire table: each wire with its two ends, plug, length and thickness, so the cables, plugs, pins and the crimp tool are all counted.
5. A part that needs an adapter, a cable or a driver is not available until that is found in stock too, and the list counts them together.

## The shops, and how each can be read

What the engineers found from 2026-12-20 to 2026-12-23. A shop's site changes, so try it again and write
down what you saw today. Check a shop's domain against the rule above before its stock counts: the domain is `.co.za`,
`.net.za` or `.org.za`, or it is Takealot or RS South Africa, or the shop is out. Check the shop's December closing
dates and its order cut-off too, and put them on the list beside it, since they decide when a part ships.

| Shop | How it can be read |
|---|---|
| Communica (communica.co.za) | Read stock and price from its own search feed, `/search/suggest.json?q=<word>&resources[type]=product`, since its product pages rate-limit (429 every time on 2026-12-21). The feed says "available" and gives no count. Its prices carry no VAT words and can be without VAT, so say which you took it for. The "Resistance Value" line on a resistor's page can be wrong (a 750 kΩ part listed as 750 Ω), so order by the code. Its closing dates are pictures, so open and look at them. A data sheet opens at `archive.communica.co.za` when the product page won't. On 2026-12-23 its site could answer with a verification page: stop there and say what was not read |
| PiShop (pishop.co.za) | Its product pages work, and an "Availability:" line gives the stock count. Its search works at `/store/index.php?rt=product/search&keyword=` (the earlier 404 was a wrong URL). Its Laser page has camera stands. Searching "zip tie" found ties that "cable tie" missed on its first page (2026-12-22) |
| Mantech (mantech.co.za) | Its `Stock.aspx?Query=` returns the same page for any word, so it doesn't filter and can't be searched |
| Botshop, Bobshop | Their searches return the same page for any word, so a result there proves nothing. Take their domains only if confirmed |
| A marketplace such as Fruugo | It may ship from overseas. Read the shipping origin on the listing, and a part that ships from abroad is out under [decision record 0001][n0001] |
| DIYElectronics (diyelectronics.co.za) | Refused with a 403 earlier on 2026-12-21 and opened later that day, so try again. Its search page showed prices, not stock |
| Rabtron (www.rabtron.co.za) | Search was refused with a 403 earlier on 2026-12-21 and opened later that day, so try again. A product page opened and showed price ("Tax included") and stock wording. Its stock is on its product page, and the source carries a stock count which the rendered page may hide. Its closing notice is on its home page, and a product page can still show stock while it is closed |
| Make Electronics, Durban (make.net.za) | A product page opened on 2026-12-21 and showed the price including VAT, a stock count and "Durban Stock". An order after its cut-off holds the stock and ships when it reopens. Its home page carries more than one closing notice, so read the one not marked hidden |
| Hobbytronics (www.hobbytronics.co.za), Netram (www.netram.co.za) | Pages and searches opened. Hobbytronics' prices carry no VAT words, so their VAT basis is "not stated". Netram showed no wavelength, maker or data sheet for its 5 mm IR LED |
| Builders (www.builders.co.za) | Its pages need a browser to show price or stock: a plain fetch got only an "Are you a human?" check on 2026-12-22. Leave both marked for Louis to read |
| Buco (buco.co.za), a hardware chain | For felt, foam and tape. Its pages answered 403 on 2026-12-22, so try again, and leave price and stock for Louis to read if they stay refused |
| Leroy Merlin South Africa (leroymerlin.co.za) | For felt, foam and tape. Its `/search` returned 404 on 2026-12-22, and its home page links searches as `/catalogsearch/result/?q=`, which answered 403 that day, so try that one again |
| ACDC (acdc.co.za) | Search opened, product pages answered 403. Prices there were ex VAT |
| MiRO (www.miro.co.za) | Search opened, but price and stock are hidden from guests |
| Micro Robotics (robotics.org.za) | Allowed by its `.org.za` domain, for a part that ships from stock in South Africa. Its site answered 403 on 2026-12-21 and again on 2026-12-23, so it is unread. Leave its price and stock for Louis to read |
| RoboFactory | Its search opened. The evidence names no domain for it, so check the domain against the rule before its stock counts |
| Leobot (leobot.net) | Not on `.co.za`, `.net.za` or `.org.za`, so out, however good the stock |
| Takealot (takealot.com) | Allowed by name, though its domain is neither (Louis, 2026-12-21: "takealot is also fine I see they have"). A plain page fetch can come back empty. Read the price, the stock and the warehouse where they can be read. If a read is refused, stop there and leave them marked for Louis to read, never another way round. One page can mix a local and an overseas offer, and each offer's delivery estimate tells them apart, so take the offer that says "In stock" with a local centre (CPT, JHB or DBN). "Ships in 14 - 16 work days from global seller" is from overseas and out. "Ships in 4 - 6 work days" names no warehouse, so it is not proof of local stock |
| RS South Africa (za.rs-online.com) | Allowed by name (Louis, 2026-12-21: "we can also look for parts at za.rs"), only for a part that ships from stock in South Africa, read on the listing. It shows a price without VAT and one with it, so take the one with VAT, and add VAT only where just the price without it can be read. A listing on back order is not stock. Its delivery page, read on 2026-12-21: delivery is R130 without VAT on online orders under R1,500 without VAT, "next working day" means stock here, and "4 to 6 working days" means an item not held locally, so no pick. Guest checkout by card is from a search engine's copy, so "confirm live". It refused our reading of a product page with 403 that day. On 2026-12-22 its home page opened and showed closing dates, while product pages still answered 403 |
| Social Media Guru (www.socialmediaguru.co.za) | A product page opened on 2026-12-22 with price, "In stock" and delivery, but no stock count and no shipping origin. Its stock comes from suppliers, so ask whether the item ships from inside South Africa before it counts |
| Automarine (www.automarine.co.za) | A product page opened on 2026-12-22 with price and a stock count. The price sits deep in the page |
| A. Bassa (abassa.co.za) | A product page opened on 2026-12-22 with a stock count and a closing notice |
| HellermannTyton's own shop | It showed stock, and prices without VAT, on 2026-12-22. The evidence names no domain for it, so check the domain against the rule before its stock counts |

A shop other than Takealot that answers 403 or 429 is tried again and said to be unread, never guessed at. When a
product page answers 429 but the shop's search feed works, the feed is the read, and the write-up names it as the
source. A wavelength or a maker missing from a listing is "not stated", and the part is not counted as the one wanted.

When one shop page gives two figures for a part, name both and use the lower. When a listing contradicts itself in
its title, its description, its fields or its address, that sentence is overruled for the part's ratings and sizes:
name every one from the worst case, the higher for a drop or an outside size, and mark the part "not confirmed" until
the maker's sheet settles it. A Takealot listing titled "felt" whose fields say "Materials: Plastic" is such a listing:
its material is not confirmed.

A shop that can't be read or opened is said so in the write-up, never priced from memory. A search engine's copy may give a link and never a pick, and Louis reads the price and stock himself.


## Two links for every part

Louis, 2026-12-21: "look for all parts if they are also at takealot, or compatible ones. what I mean is always include
the takealot link and another shop". Every part row carries a Takealot link and the link of one other shop, and says
"none found" where there is none, in every list of parts. A compatible part in place of the exact one says what differs.

A full order list names every cable, plug, pin and tool, each with both links or "none found", counted from the wire table that `/design-a-circuit` has the electronics engineer make (Louis,
2026-12-21: "full part list every cable plug tool etc", "and where to buy it with links").

## Check the order quantity

For each exact maker code subtract verified stock and bundled items from the build quantity. Round the remaining quantity up to whole supplier packs. Show unused spares separately and price the actual pack count.
Before you call a part a spare, count how many the design uses, on the drawing as it is that day.
Before a part goes on a breadboard list, check that its code's suffix is not a surface-mount package.

Some chips sold are copies that behave differently. For a part that protects something, name the maker and an authorised
distributor, else write "unproven".

## Checks

Compare like quantities in rand including VAT and delivery. Show a subtotal plus unknowns if any cost is unresolved.
Add the totals up again from the rows after every change or merge. A shop's sum is written in the order list only, and a
plan links to it. A list that counts parts from another engineer's page changes in the same commit as that page.

A list kept for Louis is called a list until his order page shows it as ordered. It names every line, and the page or
wire that needs it, not only its sum. Each row is in one of three states: ordered (an order page shows it), bought by
Louis's word, written "said bought, not confirmed", or not known to be bought. The page says which of the three its
totals count. When Louis gets a list to order from, save its rows word for word on the order page the same day. A list
for one shop also names every part and tool the same job needs from elsewhere, so nobody finds out at the bench.

## Handing it over

Give Louis the cost to complete the build separately from its replacement cost, with links and alternatives for unavailable lines.

## An example

The Eye list records the standard Camera Module 3, 76 degree, as its camera. Check the supplied cable against the Pi before adding a cable to the order.

## References

- [NASA product implementation](https://www.nasa.gov/reference/5-1-product-implementation/)

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [Decision record 0001][n0001], the rule on where a part comes from
- [Camera documentation](https://www.raspberrypi.com/documentation/accessories/camera.html)
- [Framework procedure](https://github.com/bosbevk/louis-agent/blob/ae3e061856582de9211034d491d4c7bbdcd4f626/.claude/skills/buy-the-hardware/SKILL.md)

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
