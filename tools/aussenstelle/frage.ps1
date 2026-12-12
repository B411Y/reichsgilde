<#
Fragt vor einem schweren Auftrag, ob die Außenstelle den PC nutzen darf.
Beispiel: powershell -NoProfile -ExecutionPolicy Bypass -File frage.ps1 -Aufgabe "Klicktest" -Minuten 15
Ausgang: 0 = erlaubt, 1 = abgelehnt oder keine Antwort, 2 = KI läuft, 3 = gesperrt.
#>
param(
    [Parameter(Mandatory = $true)][string]$Aufgabe,
    [int]$Minuten = 10
)

. (Join-Path $PSScriptRoot 'gemeinsam.ps1')

$leerlaufGrenzeSekunden = 600
$wartezeitSekunden = 180
$kopf = "Aufgabe: $Aufgabe | etwa $Minuten Min."

# 1. Läuft eine KI auf dem PC, startet die Außenstelle nichts.
$ki = @(Hole-LaufendeKi)
if ($ki.Count -gt 0) {
    $namen = $ki -join ', '
    Schreibe-Log "KI läuft ($namen) | $kopf"
    Write-Output "KI läuft: $namen. Nichts starten."
    exit 2
}

# 2. Notschalter.
if (Ist-Gesperrt) {
    Schreibe-Log "gesperrt | $kopf"
    Write-Output 'Gesperrt (Sperrdatei STOPP). Nichts starten.'
    exit 3
}

# 2b. Zeitfreigabe des Nutzers (reichsgilde-freigabe, Nutzer 09.12.2026): bis zum Zeitpunkt in FREIGABE_BIS ohne Frage erlaubt.
#     KI-Prüfung und Notschalter oben gelten weiter vorrangig.
$freigabeDatei = Join-Path $script:Ordner 'FREIGABE_BIS'
if (Test-Path -LiteralPath $freigabeDatei) {
    $bis = [datetime]::MinValue
    $roh = (Get-Content -LiteralPath $freigabeDatei -Raw -Encoding UTF8).Trim()
    if ([datetime]::TryParseExact($roh, 'yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture, 'None', [ref]$bis) -and (Get-Date) -lt $bis) {
        Schreibe-Log "erlaubt (Zeitfreigabe bis $roh, ohne Frage) | $kopf"
        Write-Output "Erlaubt: Zeitfreigabe bis $roh."
        exit 0
    }
}

# 3. Leerlaufzeit von Windows (letzte Eingabe an Maus oder Tastatur).
if (-not ('LeerlaufHelfer' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class LeerlaufHelfer {
    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    // Sekunden seit der letzten Eingabe, -1 wenn nicht ermittelbar.
    public static long Sekunden() {
        LASTINPUTINFO info = new LASTINPUTINFO();
        info.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
        if (!GetLastInputInfo(ref info)) { return -1; }
        uint jetzt = unchecked((uint)Environment.TickCount);
        return (long)(unchecked(jetzt - info.dwTime) / 1000);
    }
}
'@
}

# Hebt eine 16-Bit-PCM-WAV-Datei auf etwa 90 % Vollaussteuerung an (wie ein Lautstärkeregler in der Datei).
if (-not ('KlangHelfer' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
public static class KlangHelfer {
    public static void Normalisieren(string quelle, string ziel) {
        byte[] b = File.ReadAllBytes(quelle);
        if (BitConverter.ToInt16(b, 20) != 1 || BitConverter.ToInt16(b, 34) != 16) {
            throw new InvalidDataException("Kein 16-Bit-PCM");
        }
        int i = 12;
        while (i + 8 <= b.Length) {
            string id = System.Text.Encoding.ASCII.GetString(b, i, 4);
            int laenge = BitConverter.ToInt32(b, i + 4);
            if (id == "data") {
                int ende = Math.Min(b.Length, i + 8 + laenge);
                int spitze = 1;
                for (int j = i + 8; j + 1 < ende; j += 2) {
                    spitze = Math.Max(spitze, Math.Abs((int)BitConverter.ToInt16(b, j)));
                }
                double faktor = Math.Max(1.0, 0.9 * 32767 / spitze);
                for (int j = i + 8; j + 1 < ende; j += 2) {
                    int wert = (int)Math.Round(BitConverter.ToInt16(b, j) * faktor);
                    short s = (short)Math.Max(-32768, Math.Min(32767, wert));
                    b[j] = (byte)(s & 0xFF);
                    b[j + 1] = (byte)((s >> 8) & 0xFF);
                }
                File.WriteAllBytes(ziel, b);
                return;
            }
            i += 8 + laenge + (laenge % 2);
        }
        throw new InvalidDataException("Kein data-Block");
    }
}
'@
}

$leerlauf = -1
try { $leerlauf = [LeerlaufHelfer]::Sekunden() } catch { $leerlauf = -1 }
if ($leerlauf -ge $leerlaufGrenzeSekunden) {
    $min = [int][math]::Floor($leerlauf / 60)
    Schreibe-Log "erlaubt (Leerlauf $min Min., ohne Frage) | $kopf"
    Write-Output "Erlaubt: PC seit $min Minuten unbenutzt."
    exit 0
}

# 4. Nutzer fragen.
$script:Ergebnis = 'Zeitablauf'
try {
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing
    [System.Windows.Forms.Application]::EnableVisualStyles()

    $form = New-Object System.Windows.Forms.Form
    $form.Text = 'Reichsgilde – Anfrage'
    $form.TopMost = $true
    $form.StartPosition = 'CenterScreen'
    $form.FormBorderStyle = 'FixedDialog'
    $form.ControlBox = $false
    $form.MinimizeBox = $false
    $form.MaximizeBox = $false
    $form.ClientSize = New-Object System.Drawing.Size(520, 220)

    $text = New-Object System.Windows.Forms.Label
    $text.Text = "Der Teamleiter von Reichsgilde möchte den PC nutzen: $Aufgabe, etwa $Minuten Minuten."
    $text.Font = New-Object System.Drawing.Font('Segoe UI', 11)
    $text.Location = New-Object System.Drawing.Point(20, 20)
    $text.Size = New-Object System.Drawing.Size(480, 90)
    $form.Controls.Add($text)

    $zaehler = New-Object System.Windows.Forms.Label
    $zaehler.Font = New-Object System.Drawing.Font('Segoe UI', 11, [System.Drawing.FontStyle]::Bold)
    $zaehler.Location = New-Object System.Drawing.Point(20, 115)
    $zaehler.Size = New-Object System.Drawing.Size(480, 28)
    $form.Controls.Add($zaehler)

    $erlauben = New-Object System.Windows.Forms.Button
    $erlauben.Text = 'Erlauben'
    $erlauben.Location = New-Object System.Drawing.Point(90, 160)
    $erlauben.Size = New-Object System.Drawing.Size(150, 40)
    $erlauben.Add_Click({ $script:Ergebnis = 'Erlaubt'; $form.Close() })
    $form.Controls.Add($erlauben)

    $ablehnen = New-Object System.Windows.Forms.Button
    $ablehnen.Text = 'Ablehnen'
    $ablehnen.Location = New-Object System.Drawing.Point(280, 160)
    $ablehnen.Size = New-Object System.Drawing.Size(150, 40)
    $ablehnen.Add_Click({ $script:Ergebnis = 'Abgelehnt'; $form.Close() })
    $form.Controls.Add($ablehnen)

    # Die Eingabetaste lehnt ab: ein versehentlicher Tastendruck erlaubt nichts.
    $form.AcceptButton = $ablehnen
    $form.CancelButton = $ablehnen

    $script:Rest = $wartezeitSekunden
    $zaehler.Text = "Ohne Antwort wird abgelehnt in: {0}:{1:00}" -f [int][math]::Floor($script:Rest / 60), ($script:Rest % 60)

    # Deutlicher, aber ruhiger Windows-Benachrichtigungsklang (vom Nutzer ausgesucht).
    # Die Windows-Datei ist leise aufgenommen; einmalig wird eine lautere Kopie angelegt.
    # Klappt das nicht, bleibt der leisere Systemton.
    $klangDatei = Join-Path $env:SystemRoot 'Media\Windows Notify System Generic.wav'
    $klangLaut = Join-Path $script:Ordner 'anfrage-klang.wav'
    $klang = $null
    try {
        if (-not (Test-Path -LiteralPath $klangLaut) -and (Test-Path -LiteralPath $klangDatei)) {
            Stelle-OrdnerSicher
            [KlangHelfer]::Normalisieren($klangDatei, $klangLaut)
        }
        if (Test-Path -LiteralPath $klangLaut) { $klang = New-Object System.Media.SoundPlayer $klangLaut }
    } catch {
        Schreibe-Log "Klang nicht vorbereitet: $($_.Exception.Message)"
    }
    $klingeln = {
        try {
            if ($klang) { $klang.Play() } else { [System.Media.SystemSounds]::Exclamation.Play() }
        } catch { }
    }

    $uhr = New-Object System.Windows.Forms.Timer
    $uhr.Interval = 1000
    $uhr.Add_Tick({
        $script:Rest--
        $zaehler.Text = "Ohne Antwort wird abgelehnt in: {0}:{1:00}" -f [int][math]::Floor($script:Rest / 60), ($script:Rest % 60)
        if ($script:Rest -le 0) {
            $script:Ergebnis = 'Zeitablauf'
            $form.Close()
        } elseif ($script:Rest % 20 -eq 0) {
            & $klingeln
        }
    })

    $form.Add_Shown({
        $form.Activate()
        $uhr.Start()
        & $klingeln
    })

    [void]$form.ShowDialog()
    $uhr.Stop()
    $form.Dispose()
} catch {
    $script:Ergebnis = 'Fehler'
    Schreibe-Log "Fehler beim Fenster: $($_.Exception.Message) | $kopf"
}

Schreibe-Log "$($script:Ergebnis) | $kopf"
if ($script:Ergebnis -eq 'Erlaubt') {
    Write-Output 'Erlaubt.'
    exit 0
}
Write-Output "Nicht erlaubt ($($script:Ergebnis))."
exit 1
