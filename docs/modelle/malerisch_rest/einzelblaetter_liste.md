# Alte Einzelblätter `neubau/*trim*.png` (zur Laufzeit nicht geladen)

Stand 01.12.2026, Schritt 5 der Umstellung auf den malerischen Realismus. Das Spiel lädt von den Neubau-Blättern nur die Ebenen
(`haeuser_ebenen_*`, `innen_ebenen_*`, `rathaus_ebenen_*`) sowie `dom_trim_*`, `dom_evangelisch_trim_*`, `dom_innen_trim_*` und
`rathaus_innen_trim_*` (alle im neuen malerischen Stil). Die folgenden 25 Blätter (je Albedo, Normale, ORM) sind nur Quelle der Ebenen
(`tools/modelle/neubau/trimsheet_ebenen.py`, `trimsheet*.py`) und liegen noch im alten Foto-Stil. **Nicht gelöscht, nicht umgerechnet; die Entscheidung trifft der Nutzer.**

Geprüft mit `grep` auf `game/scripts`, `game/assets/shader`, `game/daten` (Namen kommen nur als Schlüssel für die Ebenennummer vor, `Steinebenen.InnenBlaetter`, `Stadtansicht.Neubau.cs`) und in `Vorladen.cs` (lädt nur die Ebenen).

| Blatt | Größe (3 Dateien) |
|---|---|
| `neubau/innen_trim_{albedo,normal,orm}.png` | 10.6 MB |
| `neubau/innen_trim_elb_{albedo,normal,orm}.png` | 11.5 MB |
| `neubau/innen_trim_halbling_{albedo,normal,orm}.png` | 10.5 MB |
| `neubau/innen_trim_s23_{albedo,normal,orm}.png` | 10.6 MB |
| `neubau/innen_trim_s23_elb_{albedo,normal,orm}.png` | 12.2 MB |
| `neubau/innen_trim_s23_halbling_{albedo,normal,orm}.png` | 10.8 MB |
| `neubau/innen_trim_s23_zwerg_{albedo,normal,orm}.png` | 10.6 MB |
| `neubau/innen_trim_zwerg_{albedo,normal,orm}.png` | 10.4 MB |
| `neubau/raeume_innen_trim_{albedo,normal,orm}.png` | 10.1 MB |
| `neubau/raeume_innen_trim_elb_{albedo,normal,orm}.png` | 11.3 MB |
| `neubau/raeume_innen_trim_halbling_{albedo,normal,orm}.png` | 9.5 MB |
| `neubau/raeume_innen_trim_zwerg_{albedo,normal,orm}.png` | 10.3 MB |
| `neubau/rathaus_trim_{albedo,normal,orm}.png` | 9.3 MB |
| `neubau/trim_{albedo,normal,orm}.png` | 10.1 MB |
| `neubau/trim_elb_{albedo,normal,orm}.png` | 10.5 MB |
| `neubau/trim_halbling_{albedo,normal,orm}.png` | 10.3 MB |
| `neubau/trim_s2_{albedo,normal,orm}.png` | 9.6 MB |
| `neubau/trim_s2_elb_{albedo,normal,orm}.png` | 12.0 MB |
| `neubau/trim_s2_halbling_{albedo,normal,orm}.png` | 9.0 MB |
| `neubau/trim_s2_zwerg_{albedo,normal,orm}.png` | 9.8 MB |
| `neubau/trim_s3_{albedo,normal,orm}.png` | 8.7 MB |
| `neubau/trim_s3_elb_{albedo,normal,orm}.png` | 11.8 MB |
| `neubau/trim_s3_halbling_{albedo,normal,orm}.png` | 7.5 MB |
| `neubau/trim_s3_zwerg_{albedo,normal,orm}.png` | 9.4 MB |
| `neubau/trim_zwerg_{albedo,normal,orm}.png` | 8.7 MB |

Zusammen etwa 255 MB. Folgen einer Löschung: Die Ebenen lassen sich aus den Blättern nicht mehr neu bauen (`trimsheet_ebenen.py`); `neubau.py` rechnet seit dem Neubau-Schritt aber direkt aus dem Git-Stand `411cdbcf` und braucht sie nicht. Das Asset-Protokoll (`docs/assets/protokoll.csv`) und die `HERKUNFT.md` müssten dann angepasst werden.
