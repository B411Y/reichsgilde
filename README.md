# Auftragsliste

Dieser Branch enthält nur die gemeinsame Auftragsliste `AUFTRAEGE.md` aller KI-Agenten. Er wird **nie** nach `main` gemergt. Die Regeln stehen in der `CLAUDE.md` auf `main` unter „Gemeinsame Auftragsliste“.

- Lesen: `git fetch origin auftragsliste`, dann `git show origin/auftragsliste:AUFTRAEGE.md`
- Schreiben (nur Hauptsitzungen, nur im eigenen Abschnitt): eigenen Worktree anlegen (`git worktree add ../rg-auftragsliste auftragsliste`), vorher `git merge origin/auftragsliste`, committen, `git push origin auftragsliste`. Bei Ablehnung erneut fetch und merge, nie Force-Push.
- Nichts Geheimes: keine Tokens, Schlüssel, IP-Adressen, Mailadressen oder privaten Pfade zu gekauften Assets.
