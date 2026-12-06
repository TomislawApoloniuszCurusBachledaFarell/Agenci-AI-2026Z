# Klasy wydajności procesorów w grach

Przybliżona skala wydajności w grach: klasa 1 = najsłabsze, klasa 8 = najmocniejsze.
Liczy się głównie wydajność pojedynczego rdzenia i liczba rdzeni (nowe gry zwykle chcą co najmniej 6 rdzeni / 12 wątków).
To orientacyjne zestawienie, a nie wyniki testów.

Zasady:
- Komponent spełnia wymaganie, jeśli jego klasa jest **równa lub wyższa** od klasy procesora z wymagań.
- Procesory laptopowe serii **H / HS / HX** wypadają zwykle o pół do jednej klasy niżej niż desktopowe z tej samej generacji; serie **U / P** (energooszczędne) — o jedną do dwóch klas niżej.
- Gdy wymagania podają tylko liczbę rdzeni i taktowanie (np. „4 rdzenie 3,0 GHz”), porównaj liczbę rdzeni i generację — nowy 4-rdzeniowiec jest dużo szybszy od starego o tym samym taktowaniu.

| Klasa | Desktop | Laptop |
|---|---|---|
| 1 | Procesory 2-rdzeniowe: Pentium, Celeron, Athlon, Core i3 2.–7. generacji, AMD FX-4xxx | Core i3/i5 U 2-rdzeniowe (do 7. generacji), Celeron, Pentium |
| 2 | Core i5-2500K / 3570K / 4460 / 4690K, AMD FX-6300 / FX-8350, Ryzen 3 1200 / 2200G | Core i5/i7 U 8. generacji (4 rdzenie), Ryzen 3/5 2000U/3000U |
| 3 | Core i5-6600K / 7400 / 7600K, Core i7-2600K / 3770K / 4770K, Ryzen 3 3100 / 3200G, Core i3-8100 / 9100 | Core i5/i7 U 10.–11. generacji (np. i5-1135G7), Ryzen 5 4500U / 5500U, Steam Deck, Core i5-8300H |
| 4 | Core i7-6700K / 7700K, Core i5-8400 / 9400F, Ryzen 5 1600 / 2600, Ryzen 7 1700 / 2700, Core i3-10100 | Core i7-9750H, Core i5-10300H, Ryzen 5 4600H, Ryzen 7 5700U / 5825U, Core i5/i7 U 12.–13. generacji |
| 5 | Ryzen 5 3600 / 3600X, Core i5-10400 / 10600K, Core i7-8700K / 9700K, Ryzen 7 2700X / 3700X, Core i3-12100 / 13100 | **Ryzen 5 7535HS** / 6600H / 5600H, Ryzen 7 4800H, Core i7-10750H, Core i5-11400H, Core Ultra 5 125U / 7 155U |
| 6 | Ryzen 5 5600 / 5600X / 5500, Ryzen 7 5700X / 5800X, Core i5-11400 / 11600K / 12400, Core i7-10700K, Core i9-9900K / 10900K | Ryzen 7 5800H / 6800H / 7735HS, Core i7-11800H, Core i5-12500H / 13420H, Core Ultra 5 125H |
| 7 | Core i5-12600K / 13400 / 13600K / 14600K, Ryzen 5 7600 / 7600X / 9600X, Ryzen 7 5800X3D, Core i7-12700K, Core Ultra 5 245K | Core i7-12700H / 13700H / 13650HX, Ryzen 7 7840HS / 8845HS / 7745HX, Core Ultra 7 155H / 255H, Ryzen AI 9 HX 370 |
| 8 | Core i7-13700K / 14700K, Core i9-12900K / 13900K / 14900K, Ryzen 7 7700X / 7800X3D / 9700X / 9800X3D, Ryzen 9 5900X / 7900X / 7950X / 9950X, Core Ultra 7 265K / 9 285K | Core i9-13980HX / 14900HX, Ryzen 9 7945HX / 9955HX |
