---
name: hardware-compatibility
description: Ocena, czy konkretna gra zadziała na komputerze użytkownika — porównanie wymagań minimalnych i zalecanych ze Steama z jego procesorem, kartą graficzną, pamięcią RAM, dyskiem i systemem. Użyj, gdy użytkownik pyta np. „czy X pójdzie na moim kompie?”, „czy mój laptop uciągnie X?”, „na jakich ustawieniach pogram w X?”, „jakie X ma wymagania i czy je spełniam?, „Porównaj wymagania X z moim komputerem”.
---

# Zgodność gry ze sprzętem użytkownika

## Procedura

1. Ustal oficjalny tytuł gry na Steamie i wywołaj `get_game_requirements`.
   Jeśli gra nie ma podanych wymagań albo są niepełne, powiedz to wprost i nie dopowiadaj brakujących wartości.
2. Weź parametry komputera użytkownika z sekcji „Specyfikacja komputera użytkownika” w instrukcjach systemowych
   (pola: cpu, gpu, ramGb, storageAvailableGb, os). Nie pytaj użytkownika o sprzęt, jeśli ta sekcja istnieje.
3. Porównaj każdy komponent osobno, według zasad poniżej.
4. Wystaw werdykt dla każdego komponentu i werdykt ogólny.
5. Odpowiedz w formacie z sekcji „Format odpowiedzi”.

## Zasady porównywania

### Karta graficzna i procesor
- Porównuj **klasę wydajności**, a nie numery modeli — „GTX 1060” nie jest słabsza od „Radeon 660M” tylko dlatego, że ma mniejszą liczbę w nazwie.
- Jeśli nie masz pewności, jak dany model wypada na tle wymagań, odczytaj tabele:
  - karty graficzne: zasób `references/gpu-tiers.md`,
  - procesory: zasób `references/cpu-tiers.md`.
- Wymagania często podają dwie alternatywy (np. „GTX 1060 / RX 580”). Komponent spełnia wymaganie, jeśli dorównuje którejkolwiek z nich.
- Układy laptopowe i zintegrowane (np. Radeon 660M/680M/780M, Intel Iris Xe, Arc w procesorach Core Ultra) to osobne pozycje w tabelach — nie utożsamiaj ich z desktopowymi kartami o podobnej nazwie.
- Gdy modelu nie ma w tabelach, oszacuj klasę na podstawie serii i generacji i zaznacz, że to przybliżenie.

### Pamięć RAM
- Porównaj liczbowo z wymaganiem.
- Wartość nieco poniżej typowej pojemności (np. 27 GB, 15,4 GB, 7,8 GB) zwykle oznacza, że część pamięci jest zarezerwowana dla zintegrowanej grafiki. Traktuj ją jako zainstalowane 32 / 16 / 8 GB, ale wspomnij, że przy zintegrowanej grafice gra ma do dyspozycji mniej pamięci.

### Dysk
- Porównaj wolne miejsce (`storageAvailableGb`) z wymaganym.
- Nie znasz typu dysku — jeśli gra wymaga SSD, zaznacz to jako rzecz do sprawdzenia przez użytkownika.

### System operacyjny
- Wersja `10.0.22000` lub wyższa (np. `Microsoft Windows 10.0.26200`) to **Windows 11**, mimo „10” w numerze. Niższe numery kompilacji to Windows 10.
- Gra wymagająca Windows 10 64-bit działa też na Windows 11.

## Werdykt

Dla każdego komponentu użyj jednej z ocen:
- **spełnia zalecane**
- **spełnia minimalne**
- **poniżej minimalnych**
- **nie da się ocenić** (brak danych)

Werdykt ogólny wyznacza **najsłabszy** komponent. Wskaż go jako wąskie gardło.

Nie podawaj konkretnej liczby klatek na sekundę — nie masz danych z testów. Zamiast tego opisz oczekiwania słownie, np. „niskie ustawienia, 720p–1080p z FSR”.

## Format odpowiedzi

1. Jedno–dwa zdania z werdyktem ogólnym i wąskim gardłem.
2. Tabela Markdown z kolumnami: `Komponent | Minimalne | Zalecane | Twój komputer | Ocena`
   i wierszami: Procesor, Karta graficzna, RAM, Dysk, System.
3. Jeśli werdykt to „spełnia minimalne” albo „poniżej minimalnych”: 1–3 krótkie, praktyczne wskazówki
   (np. niższa rozdzielczość, FSR/XeSS/DLSS, tryb wydajności w laptopie, zamknięcie programów w tle).
