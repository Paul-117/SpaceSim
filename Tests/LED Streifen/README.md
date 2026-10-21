# Pico WS2815 LED-Streifen-Test

Dieser Test steuert den BTF-LIGHTING WS2815 LED-Streifen am Raspberry Pi Pico.
Er sendet einen cyanfarbenen Lichtimpuls durch die 150 LEDs und schaltet sie
anschließend wieder aus.

## Verdrahtung

- Pico GP0 -> LED-Streifen `DI`
- Pico GP1 -> LED-Streifen `BI`
- Pico GND -> Stromversorgungs-GND des Streifens
- Der WS2815 wird separat mit 12 V versorgt.

Niemals die 12-V-Leitung mit einem Pico-Pin verbinden. Fuer eine dauerhaft
zuverlaessige Datenverbindung wird ein 3,3-V-auf-5-V-Level-Shifter empfohlen,
zum Beispiel ein 74AHCT125.

## Pico vorbereiten

1. Pico mit MicroPython ueber USB verbinden.
2. [pico_main.py](pico_main.py) in Thonny oeffnen.
3. Die Datei auf dem Pico als `main.py` speichern.
4. Den Pico neu starten. Er meldet ueber USB-Serial `READY WS2815`.

Die Firmware ist bereits fuer GP0, GP1 und 150 LEDs konfiguriert.

## Windows-Oberflaeche starten

Starte `LED-Streifen-Tester.exe` im selben Ordner. In der UI:

1. COM-Port waehlen, normalerweise `COM9`.
2. Impulsdauer einstellen.
3. `LICHTIMPULS SENDEN` druecken.

Mit `STREIFEN AUSSCHALTEN` wird jeder Pixel sofort abgeschaltet.

## Serielle Befehle

- `PULSE` oder `PULSE 900` - Impuls starten.
- `OFF` - alle LEDs ausschalten.
