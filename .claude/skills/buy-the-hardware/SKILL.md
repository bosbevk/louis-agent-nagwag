---
name: buy-the-hardware
description: Prices Nagwag hardware without placing orders. Use when asked to check South African parts, availability and delivered cost. Holds the checks, evidence and handover.
---

# Buy the hardware

Check South African parts, availability and delivered cost. Record the result in the existing part write-up.

1. Louis buys. Never place an order or request credentials.
2. Keep unknown price, availability and compatibility explicit.
3. **A part is bought only from a South African shop whose site is on a `.co.za` domain**
   ([decision record 0001][n0001]; Louis, 2026-12-20: "no RS only .co.za domains", "no DigiKey"). RS South Africa
   (za.rs-online.com) is out. So is a `.co.za` site that ships from overseas, such as DigiKey South Africa
   (digikey.co.za): the domain alone isn't enough, where the shop ships from counts too. A part no such shop stocks is missing, and
   the design changes before anything is priced.
4. A price taken from a search engine's copy of a page, not read on the shop's own page that day, is marked
   "confirm live".

## Steps

1. Read the current maker drawings and package contents online. Check revision, connector, dimensions and ratings against the build.
2. Reconcile owned items with required quantities, including cables, storage, power and tools. Distinguish spares from requirements.
3. Open each South African supplier page that day. Link the exact item and record date, stock wording, VAT basis, lead time, delivery and returns.

## The shops, and how each can be read

What the electronics engineer found on 2026-12-20 and 2026-12-21. A shop's site changes, so try it again and write
down what you saw today. Check a shop's domain against the rule above before its stock counts: the domain is `.co.za`
or the shop is out.

| Shop | How it can be read |
|---|---|
| Communica (communica.co.za) | Its search endpoint works. Its product pages rate-limit (429 every time on 2026-12-21), so read stock and price from search results. A data sheet opens at `archive.communica.co.za` when the product page won't |
| PiShop (pishop.co.za) | Its product pages work. Its search works at `/store/index.php?rt=product/search&keyword=` (the earlier 404 was a wrong URL) |
| Mantech (mantech.co.za) | Its `Stock.aspx?Query=` returns the same page for any word, so it doesn't filter and can't be searched |
| DIYElectronics (diyelectronics.co.za) | Answered 403 |
| Rabtron (www.rabtron.co.za) | Search answered 403, but a product page opened and showed price ("Tax included") and stock wording. It said it was shut until 4 January |
| Hobbytronics (www.hobbytronics.co.za), Netram (www.netram.co.za) | Pages opened. Netram showed no wavelength, maker or data sheet for its 5 mm IR LED |
| ACDC (acdc.co.za) | Search opened, product pages answered 403. Prices there were ex VAT |
| MiRO (www.miro.co.za) | Search opened, but price and stock are hidden from guests |
| Micro Robotics (robotics.org.za) | Not a `.co.za` domain, so out under [decision record 0001][n0001]. It also answered 403 |
| Leobot (leobot.net), Takealot (a `.com`) | Not `.co.za` domains, so out, however good the stock |

A shop that answers 403 or 429 is tried again and said to be unread, never guessed at. A wavelength or a maker missing from a listing is "not stated", and the part is not counted
as the one wanted.

A shop that can't be read is said so in the write-up, never priced from memory.

## Check the order quantity

For each exact maker code subtract verified stock and bundled items from the build quantity. Round the remaining quantity up to whole supplier packs. Show unused spares separately and price the actual pack count.

## Checks

Compare like quantities in rand including VAT and delivery. Show a subtotal plus unknowns if any cost is unresolved.

## Handing it over

Give Louis the cost to complete the build separately from its replacement cost, with links and alternatives for unavailable lines.

## An example

The Eye list records an owned Camera Module 3 NoIR Wide. Check the supplied cable against the Pi before adding a cable to the order.

## References

- [NASA product implementation](https://www.nasa.gov/reference/5-1-product-implementation/)

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [Decision record 0001][n0001], the rule on where a part comes from
- [Camera documentation](https://www.raspberrypi.com/documentation/accessories/camera.html)
- [Framework procedure](https://github.com/bosbevk/louis-agent/blob/ae3e061856582de9211034d491d4c7bbdcd4f626/.claude/skills/buy-the-hardware/SKILL.md)

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
