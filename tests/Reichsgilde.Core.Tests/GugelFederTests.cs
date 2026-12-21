using System.Numerics;
using Reichsgilde;

internal static class GugelFederTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Zipfel folgt der Schwerkraft und pendelt nach der Wende aus", Schwingen);
        yield return ("Gugel bleibt beim Bücken vor der Kragenfläche und beginnt nach Sprung neu", Kragen);
    }

    private static Vector3[] Bahn(float x, float z) =>
        [new(x,.24f,z), new(x,.16f,z), new(x,.08f,z), new(x,0,z)];

    private static void Schwingen()
    {
        var feder = new GugelFeder();
        Vector3[] aussen = [-Vector3.UnitZ,-Vector3.UnitZ,-Vector3.UnitZ];
        var ruhe = Bahn(0,0);
        feder.Schritt(.02f,ruhe,aussen,1,true);
        var schritt = Bahn(.02f,0);
        feder.Schritt(.02f,schritt,aussen,1,false);
        Pruefe.Wahr(feder[2].X < feder[0].X && feder[0].X < 0, "Trägheit fehlt");
        for (int j=0;j<180;j++) feder.Schritt(.02f,schritt,aussen,1,false);
        Pruefe.Wahr(MathF.Abs(feder[2].X)<.0001f && feder[2].Y<0, "Gewicht oder Dämpfung fehlt");
    }

    private static void Kragen()
    {
        var feder = new GugelFeder();
        for (int j=0;j<400;j++)
        {
            var q = Quaternion.CreateFromYawPitchRoll(j*.07f,1.3f*MathF.Sin(j*.05f),0);
            var n = Vector3.Transform(-Vector3.UnitZ,q);
            var bahn = Bahn(0,0).Select(p => Vector3.Transform(p,q)).ToArray();
            feder.Schritt(j%3==0 ? .08f : .012f,bahn,[n,n,n],1,false);
            for (int i=0;i<3;i++)
            {
                Pruefe.Wahr(Vector3.Dot(feder[i],n)>=-1e-6f, "Kragen durchdrungen");
                Pruefe.Wahr(feder[i].Length()<=.01201f+.011f*i, "Hub überschritten");
            }
        }
        feder.Schritt(.02f,Bahn(3,0),[-Vector3.UnitZ,-Vector3.UnitZ,-Vector3.UnitZ],1,false);
        Pruefe.Gleich(Vector3.Zero,feder[2]);
    }
}
