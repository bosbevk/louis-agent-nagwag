# 850 nm parts from .co.za shops: evidence, read 2026-12-21

## Shops tried

| Shop | What happened | 850 nm result |
|---|---|---|
| Communica (communica.co.za) | Search feed read; product pages answered 429 every time (about 6 tries, spaced); data sheets on archive.communica.co.za opened. FAQ: orders sent from Samrand branch, Centurion | L-7113SF7BT; IR ILLUMIN 20M60DEG (850 nm stated); other IR ILLUMIN lamps (wavelength not stated) |
| PiShop | Search opened (index.php?rt=product/search&keyword=) | none; only the 940 nm kit and receivers |
| Rabtron (www.rabtron.co.za) | Search 403; the product page opened | WW-E101IR3W 3 W 850 nm, R49.00 "Tax included", out of stock; shop shut until 4 January |
| Hobbytronics (www.hobbytronics.co.za) | Opened | an 850 nm phototransistor (a receiver) only; its 5 mm IR LED is 940 nm at R0,00 |
| Netram (www.netram.co.za) | Opened | "IR LED 5mm Infrared (2 pack)" COM-00230, R10.00, no wavelength, maker or sheet seen |
| ACDC (acdc.co.za) | Search opened, product pages 403 | QA320 (R359.00 ex VAT) and TIR-300 (R1,519.00 ex VAT) lamps, "In Stock", no wavelength seen |
| MiRO (www.miro.co.za) | Search opened | IRL-180 lamp; price and stock hidden from guests, no wavelength seen |
| Bob Shop | One listing opened | 48-LED 850 nm board: seller in China, so out |
| FirstShop | 429 | IRL-180/KDM-6052A seen in a search engine's result only |
| Mantech | Search page returns the same page for any word, so it was not searched | unknown |
| Micro Robotics, DIYElectronics | 403 | unknown |
| Scoop, GeeWiz, led.co.za | 403 on the front page | unknown |
| Takealot | Page returned no listings; its domain is .com | not usable |
| Leobot | leobot.net, not .co.za, so out by the rule | #4204, "850" 3 W board, R178.59 inc VAT, 3 in stock, Pretoria, dispatch from 12 January 2027 |
| BotShop, Electrocomp, Electronics123, Security Warehouse, Elvey, SA Direct, Brabek, LEDwise, Regal | Opened | nothing found by the words used |
| Yebo Electronics, Sensornation and several guessed names | no answer | unknown |

RS and DigiKey not considered (record 0001).

## Data sheets read

- L-7113SF7BT: Kingbright DSAE2823 V.11B, 17 October 2014 (used), V.10B, 9 April 2013, and the shop's linked V.6, 4 September 2007 (20 mA: 10 min, 40 typ; 50 mA: 50 min, 100 typ).
- L-53F3BT: DSAA5211 V.10, 30 January 2008. The shop's linked sheet is KDA0438 V.1 of 2001.
- FD-3IR850-N1 (Rabtron's attachment, Shenzhen Fedy): 850 nm, 1.5 to 1.8 V at 350 mA, 350 to 400 mW, 140 degrees, 12 C/W, 700 mA. Its 1.05 to 1.26 W dissipation does not match 350 mA x 1.8 V.
- IR ILLUMIN 20M60DEG and 30M80DEG: "auto-open" under 10 lux, 12 V, 114*86*86 mm. No maker, LED current or radiant output.

## Sums

- Price: 9.90 x 1.15 x 44 = 500.94; 904.94 - 159.39 + 500.94 = 1246.49. Twelve = 136.62.
- 32 mA on axis. 850: 46 (curve, 1.55 x 30) to 54 mW/sr (between 30 and 90). 940: 24 (between 20 and 30) to 31 mW/sr (curve). Ratio 1.5 to 2.3.
- Sensor, 850 over 940: assumed 1.5 to 1.8 (Mira130 58/40, OS02C10 60/40; upper figure a judgement). Not IMX708 data.
- Beam solid angle: 0.0955 sr (20 degrees) against 0.2141 sr (30 degrees), so averaged light x sensor about 1.0 to 1.8.
- LM317: (24 - 1.25 - 14.3) x 0.032 = 0.27 W. Strings 4 x 0.458 = 1.83 W.
- Eye, forty on one spot, 32 mA, 25 C typical: V.11B 1.86 (curve) to 2.16 (between its two points); V.6 2.48 to 2.56 W/sr. Times 1.15 (tolerance), 1.25 (0 C, off the curve) and 1.054 (LM317 at 1.3 V over 39 R -1%, plus 0.1 mA): V.11B 2.8 to 3.3, V.6 3.7 to 3.9. At -10 C (1.36 off the curve): V.11B 3.1 to 3.6, V.6 4.1 to 4.2. Limit 4 W/sr at 0.2 m (Vishay 81935 Rev 2.1). None is a true maximum.
- Headroom: 21.8 V + D1 0.30 to 0.39 V (onsemi 1N5820-D Rev 11: 0.39 V max at 1 A) + Q1 and Q3 0.03 V (2 x 0.128 A x 0.117 ohm, Infineon IRF9540N) + shunt 0.013 V. Spare: 1.8 V at 24.0, 0.6 V at 22.8, -0.6 V at 21.6.
- V.11B minimum at 32 mA: 23 mW/sr between its two minimums (19 by the curve).
- Lamp option, rough: 904.94 - 159.39 LEDs - 49.74 LM317s - 322.00 pack + 166.75 12 V pack + 394.45 lamp = R935.01, and the board needs redesigning for 12 V.

## The ready-made lamp

"850nm" and the price were read in Communica's own search feed on 2026-12-21, saved as raw/comm_850nm.json: "6 pcs High Power 1 Watt LEDS, 850nm" and "LED Type : 850nm", R343.00, available. R394.45 is 343.00 x 1.15, not a figure the shop shows. Its product page gave 429, and its linked sheet (D0430869123.pdf) states no wavelength.

## Lead forming

DSAE2823 V.11B pages 5 and 6: at least 3 mm from the base of the lens to the first bend, no more than two bends, hold the leads with a tool, and 0.25 mm clearance around the LED in a holder during soldering (0.5 mm at the tip and the flange).
