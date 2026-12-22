# Eye IR illuminator, revision B.2: the buy list (a proposal for Louis, never an order)

Rewritten 2026-12-21 for revision B.2 as left uncommitted on feat/N7.4-ir-revision-b, on top of 8077b85. The same list,
with each line's schematic references, is in the repository at
`hardware/eye/electronics/ir-driver/README.md`, section *The parts to buy*. That copy is the one to count against the
netlist.

Every line comes from a `.co.za` shop that ships from South Africa. Communica lines were read through its search data
(`/search/suggest.json`), because its product pages answer HTTP 429. Each line there was listed `"available": true`,
which is the shop's availability flag, not a stock count. Communica's prices are ex VAT, shown here × 1.15. The lines
new in B.1 and B.2 were read on 2026-12-21: 2N7000, BZX79C15V, 1,5KE 30CA, P6KE 30CA, MFR25F 2K7/47R/100K/470R,
1N4148, CZM5,08-2E, CFR100J-330R and the 708401 header. The rest were read on 2026-12-20. PiShop was read on 2026-12-20. Neither
shop publishes its delivery charge.

| References | Part | Shop, code | Qty | Inc VAT |
|---|---|---|---|---|
| D10–D49 | Kingbright L-53F3BT 940 nm (40 + 4) | Communica l-53f3bt | 44 | R159.39 |
| U6–U9 | LM317T (4 + 1) | Communica lm317t | 5 | R49.74 |
| Q1, Q3 | IRF9540 (2 + 1) | Communica irf9540 | 3 | R77.63 |
| Q2, Q4, Q5 | 2N7000 (3 + 1) | Communica 2n7000 | 4 | R9.66 |
| D2, D3 | BZX79C15V (2 + 1) | Communica bzx79c15v | 3 | R1.90 |
| D5 | 1,5KE 30CA TVS (1 + 1); fallback P6KE 30CA, p6ke-30ca, R5.65 ex each | Communica 1-5ke-30ca | 2 | R12.08 |
| C5, C9–C12 | 2.2 µF 100 V polyester (5 + 1) | Communica 2-2uf-100vpb22-emb | 6 | R77.28 |
| U1 | 74HCT4538E | Communica 74hct4538e | 1 | R8.49 |
| U2 | 74HCT74E | Communica 74hct74e | 1 | R6.84 |
| U3 | 74HCT32E | Communica 74hct32e | 1 | R9.78 |
| U1 | 16-pin socket | Communica STD16P ICSOC | 1 | R2.42 |
| U2, U3 | 14-pin sockets | Communica STD14P ICSOC | 2 | R4.95 |
| D1 | 1N5822 | Communica 1n5822 | 1 | R4.26 |
| D4 | 1N4007 | Communica 1n4007f | 1 | R0.46 |
| D6 | 1N4148 (1 + 1) | Communica 1n4148 | 2 | R1.15 |
| C2, C3, C6–C8 | 100 nF X7R (5 + 1) | Communica X7R0104K52T | 6 | R12.77 |
| C1 | 100 µF 63 V | Communica 100uf-63vr | 1 | R2.74 |
| C4 | 10 µF 63 V | Communica 10uf-63vr | 1 | R0.69 |
| R1–R13, R15–R28 + spares | MFR25F 1%: 3 × 2K7, 10 × 10K, 4 × 100K, 4 × 220R, 1M0, 15K, 4 × 39R, 4 × 47R spare | Communica mfr25f-* | 31 | R12.48 |
| F1 | 1 A 5×20 quick-blow (1 + 1) | Communica 1A 5X20 F/B | 2 | R4.83 |
| F1 | In-line 20 mm holder | Communica FUSE I/L 20MM | 1 | R17.76 |
| J1 | Two-way PCB screw terminal, 5.08 mm, 16 A 300 V (pack plug cut off) | Communica czm5-08-2e | 1 | R3.80 |
| J2, J4 | 40-way 2.54 mm header, cut 11 + 6 | Communica 708401 | 1 | R6.90 |
| pack | 24 V 2.5 A, plug cut off for J1 | Communica psu-swmdt-24v-2-5a | 1 | R322.00 |
| board | Double-sided protoboard 9 × 15 cm | Communica BMT D/S PROTOBOARD 9X15CM | 1 | R27.00 |
| J4 | INA219 breakout ("13 In Stock") | PiShop | 1 | R28.90 |
| U5, R14 | Waterproof DS18B20 probe with resistor ("54 In Stock") | PiShop | 1 | R34.90 |
| bench | Dummy load 330 Ω 1 W 5% | Communica cfr100j-330r | 4 | R4.14 |
| | **Total before delivery** | | | **R904.94** |

Not priced, confirm owned: a 0–40 V supply with a current limit settable to 50 mA, an oscilloscope, a multimeter.

Links are `https://www.communica.co.za/products/<code>` for each Communica code shown in lower case.

Compared with revision B, the 1K0 resistors are gone. Also new or changed since revision B:
- the 2K7, 220R ×4 and 100K ×4 resistors;
- the zeners, the TVS, the 1N4148 and a fourth 2N7000;
- the fuses (still 1 + 1, since no test blows one on purpose);
- the header;
- J1, which is now a rated screw terminal. Revision B listed "MP121 + LEAD", an inline plug that would not mate with the pack, and no .co.za 2.1 mm socket listing states a voltage rating (Multicomp rates its MJ-077N 12 V 0.5 A).

R14 comes with the probe. The J2 and J3 wiring uses the jumper sockets, wire and heat-shrink the Eye already owns
(`hardware/eye/electronics/parts.md`).
