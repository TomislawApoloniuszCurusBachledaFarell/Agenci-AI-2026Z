# Klasy wydajności kart graficznych

Przybliżona skala wydajności w grach: klasa 1 = najsłabsze, klasa 10 = najmocniejsze.
Karty w tej samej klasie mają zbliżoną wydajność. To orientacyjne zestawienie, a nie wyniki testów.

Zasady:
- Komponent spełnia wymaganie, jeśli jego klasa jest **równa lub wyższa** od klasy karty z wymagań.
- Różnica jednej klasy w dół: gra zwykle się uruchomi, ale na najniższych ustawieniach i z problemami z płynnością.
- **Laptopowe wersje** kart dedykowanych (np. „RTX 3060 Laptop GPU”) zwykle wypadają **o jedną klasę niżej** niż desktopowe odpowiedniki; przy niskim limicie mocy nawet o dwie.
- Zintegrowane grafiki korzystają ze współdzielonej pamięci RAM — wymagania dotyczące VRAM traktuj orientacyjnie.
- Wymóg ilości VRAM (np. 8 GB) to osobne kryterium: karta z mniejszą pamięcią może mieć problemy z teksturami nawet przy wystarczającej mocy.

| Klasa | Karty dedykowane (desktop) | Zintegrowane i mobilne |
|---|---|---|
| 1 | GT 710, GT 730, Radeon R5/R7 (stare) | Intel HD / UHD Graphics (np. UHD 620, UHD 630), Radeon Vega 3, Vega 6 |
| 2 | GT 1030, GTX 750 Ti, RX 550, RX 460 | Intel Iris Xe (80–96 EU), Radeon Vega 8 (Ryzen 4000/5000), Radeon 610M, GeForce MX150/MX250/MX350 |
| 3 | GTX 950, GTX 960, GTX 1050, GTX 1630, RX 560 | **Radeon 660M**, Radeon 740M, Steam Deck, GeForce MX450/MX550, Intel Arc (Core Ultra, 4 Xe) |
| 4 | GTX 1050 Ti, GTX 1650, RX 6400, Intel Arc A380 | Radeon 680M, Radeon 760M, Radeon 780M, Intel Arc (Core Ultra, 7–8 Xe), Intel Arc 130V/140V |
| 5 | GTX 970, GTX 980, GTX 1060 3/6 GB, GTX 1650 Super, RX 470/570/580/590, RX 5500 XT, RX 6500 XT | Radeon 880M/890M, GTX 1650/1660 Ti Laptop |
| 6 | GTX 1070, GTX 980 Ti, GTX 1660 / 1660 Super / 1660 Ti, RX Vega 56, RX 5600 XT, RTX 2060, RTX 3050, Intel Arc A580/A750 | RTX 3050/3050 Ti Laptop, RTX 2060 Laptop, Radeon 8060S (Ryzen AI Max) |
| 7 | GTX 1080, RTX 2060 Super, RTX 2070, RX 5700, RX 6600 / 6600 XT, RTX 3060, RTX 4060, RX 7600, Intel Arc A770, RTX 5050 | RTX 3060 Laptop, RTX 4050 Laptop, RTX 4060 Laptop |
| 8 | GTX 1080 Ti, RTX 2070 Super, RTX 2080 / 2080 Super, RX 5700 XT, RTX 3060 Ti, RTX 4060 Ti, RX 6700 XT, RX 7600 XT, Intel Arc B570/B580, RTX 5060 | RTX 3070 Laptop, RTX 4070 Laptop, RTX 5060/5070 Laptop |
| 9 | RTX 2080 Ti, RTX 3070 / 3070 Ti, RTX 4070, RX 6800, RX 7700 XT, RTX 5060 Ti, RX 9060 XT | RTX 3080 Laptop, RTX 4080 Laptop |
| 10 | RTX 3080 i wyżej, RTX 4070 Super i wyżej, RTX 5070 i wyżej, RX 6800 XT / 6900 XT / 6950 XT, RX 7800 XT i wyżej, RX 9070 / 9070 XT | RTX 4090 Laptop, RTX 5080/5090 Laptop |
