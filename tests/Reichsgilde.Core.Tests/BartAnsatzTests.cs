using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;

static class BartAnsatzTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("BartAnsatz: Kinn und Oberlippe bewegen sich unabhängig, inklusive Rand und Folgezeile", () =>
        {
            Vector3[] haut = [new(0,0,0), new(1,0,0), new(0,1,0), new(0,2,0), new(1,2,0), new(0,3,0),
                new(0,-1,0), new(0,-2,0), new(0,-3,0), new(0,1,0), new(0,1,0), new(0,1,0)];
            byte[] daten = MemoryMarshal.AsBytes(haut.AsSpan()).ToArray();
            var tfx = new byte[160 + 2 * 4 * 16];
            BitConverter.GetBytes(2).CopyTo(tfx, 4);
            BitConverter.GetBytes(4).CopyTo(tfx, 8);
            BitConverter.GetBytes(160).CopyTo(tfx, 12);
            var p = MemoryMarshal.Cast<byte, Vector4>(tfx.AsSpan(160));
            for (int i = 0; i < 4; i++)
            {
                p[i] = new(.25f,.25f,.01f + i,1);
                p[4 + i] = new(.5f,1.9f,.01f,0);
            }
            int[] index = [0,1,2,3,4,5];
            var r = BartAnsatz.Binden(tfx, daten, index, 6);
            Pruefe.Wahr(r.Length == 16 && r[0] == .25f && r[1] == .25f && r[2] == 0 &&
                r[3] == 3 && r[5] == -1.75f, "Kinn mit interpolierter Öffnung");
            Pruefe.Wahr(r[8] == .5f && r[9] == 2 && r[13] == 1, "Oberlippe auf der Kante");
            Pruefe.Wahr(BartAnsatz.Binden(tfx[..200], daten, index, 6).Length == 0 &&
                BartAnsatz.Binden(tfx, daten, [0,0,0], 6).Length == 0, "Ungültige Eingaben");
        })
    };
}
