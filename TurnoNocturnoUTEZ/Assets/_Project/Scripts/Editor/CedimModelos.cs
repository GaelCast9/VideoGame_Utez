using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Piezas torneadas y patrones de tela en metros. Cada malla conserva sus UV
// y sus submallas para inspeccionar y retocar los materiales en el editor.
internal sealed class CedimModelos
{
    internal const string Carpeta = "Assets/_Project/Art/Cedim/";
    readonly List<Vector3> vertices = new();
    readonly List<Vector2> uv = new();
    readonly List<int>[] caras = { new(), new(), new(), new(), new(), new() };
    readonly Material[] materiales;
    const int Lona = 0, Metal = 1, Laton = 2, Abrigo = 3, Hilo = 4, Oscuro = 5;

    public CedimModelos(Material[] paleta) { materiales = paleta; }
    // x = altura del aro, y = semiancho, z = profundidad.
    static Vector3 A(float h,float x,float z) => new Vector3(h,x,z);
    void Perfil(int material, Vector3 origen, Vector3[] aros, float desde = 0, float arco = 360,
        float pliegue = 0, bool faldon = false, Quaternion? giro = null)
    {
        int baseVert = vertices.Count;
        const int lados = 36;
        for (int j=0; j<aros.Length; j++)
        {
            var r=aros[j];
            for (int i=0; i<=lados; i++)
            {
                float t=(desde + arco*i/lados)*Mathf.Deg2Rad;
                float f=1+pliegue*Mathf.Cos(8*t+j*.31f);
                float caida=faldon && j==0 ? .16f*Mathf.Sin(t)+.08f*Mathf.Cos(t*7) : 0;
                Vector3 p=new Vector3(r.y*f*Mathf.Cos(t),r.x+caida,r.z*f*Mathf.Sin(t));
                vertices.Add(origen+(giro??Quaternion.identity)*p);
                uv.Add(new Vector2(i/(float)lados*2,r.x*2));
                if(j==0 || i==0) continue;
                int d=baseVert+j*(lados+1)+i, b=d-lados-1;
                caras[material].AddRange(new[]{b-1,d-1,d,b-1,d,b});

            }
        }
    }
    void Varilla(int m,Vector3 a,Vector3 b,float radio)
    {
        Vector3 d=b-a;
        Perfil(m,a,new[]{A(0,.001f,.001f),A(.003f,radio,radio),A(d.magnitude-.002f,radio,radio),A(d.magnitude,.001f,.001f)},giro:Quaternion.FromToRotation(Vector3.up,d));
    }
    void Junta(Vector3 p,float r) => Perfil(Laton,p,new[]{A(-r,.01f,.01f),A(-r*.6f,r*.82f,r*.82f),A(0,r,r),A(r*.65f,r*.8f,r*.8f),A(r,.01f,.01f)});
    void Forma(Vector3 p,float escala=1)
    {
        Vector3[] a={A(0,.19f,.14f),A(.08f,.27f,.19f),A(.26f,.23f,.16f),A(.39f,.22f,.17f),
            A(.53f,.31f,.22f),A(.68f,.36f,.235f),A(.78f,.37f,.19f),A(.83f,.24f,.15f),A(.88f,.09f,.09f)};
        for(int i=0;i<a.Length;i++) a[i]*=escala;
        Perfil(Lona,p,a);
        for(int i=0;i<36;i++)
        {
            float y=.035f+i*.023f;
            int j=1;
            while(j<a.Length-1 && a[j].x<y*escala) j++;
            float profundidad=Mathf.Lerp(a[j-1].z,a[j].z,Mathf.InverseLerp(a[j-1].x,a[j].x,y*escala));
            Vector3 c=p+new Vector3(0,y*escala,profundidad+.006f);
            Varilla(Hilo,c+new Vector3(-.012f,-.005f,0),c+new Vector3(.012f,.006f,0),.004f);
        }
    }
    void Torso()
    {
        Forma(Vector3.zero,1.23f);
        Perfil(Abrigo,Vector3.zero,new[]{A(-.49f,.39f,.27f),A(-.2f,.36f,.24f),A(.28f,.31f,.23f),A(.67f,.423f,.295f),A(.91f,.51f,.27f),A(1.06f,.16f,.15f)},106,279,.07f,true);
        for(int i=0;i<14;i++)
        {
            float t=(113+i*18)*Mathf.Deg2Rad;
            Vector3 p=new Vector3(.385f*Mathf.Cos(t),-.46f+.16f*Mathf.Sin(t)+.08f*Mathf.Cos(7*t),.27f*Mathf.Sin(t));
            Varilla(Hilo,p,p+new Vector3(.014f,-.045f-i%3*.021f,.007f),.0035f);
        }
        Varilla(Metal,new Vector3(0,.98f,0),new Vector3(-.055f,1.19f,.04f),.066f);
        Vector3 cabeza=new Vector3(-.055f,1.1f,.044f);
        Perfil(Lona,cabeza,new[]{A(0,.055f,.07f),A(.055f,.106f,.108f),A(.15f,.156f,.145f),A(.275f,.177f,.158f),A(.37f,.159f,.14f),A(.435f,.11f,.10f),A(.464f,.015f,.015f)},giro:Quaternion.Euler(9,0,9));
        for(int i=0;i<13;i++)
        {
            float x=(i-6)*.021f;
            float z=.160f*Mathf.Sqrt(1-x*x/.0306f);
            Vector3 a=cabeza+Quaternion.Euler(9,0,9)*new Vector3(x,.257f+.12f*x,z+.002f);
            Varilla(Oscuro,a,a+new Vector3(.021f,.005f,0),.014f);
            if(i%2==0) Varilla(Hilo,a+Vector3.down*.018f,a+Vector3.up*.019f,.003f);
        }
        // Ocular de latón recuperado de una máquina y remaches de la máscara.
        Quaternion inclinacion=Quaternion.Euler(9,0,9);
        Vector3 ojo=cabeza+inclinacion*new Vector3(-.064f,.27f,.147f);
        Quaternion eje=Quaternion.FromToRotation(Vector3.up,(inclinacion*new Vector3(-.27f,0,1)).normalized);
        Perfil(Laton,ojo,new[]{A(-.018f,.052f,.053f),A(.022f,.058f,.058f),A(.029f,.052f,.052f),A(.021f,.041f,.041f)},giro:eje);
        Perfil(Oscuro,ojo,new[]{A(.014f,.043f,.043f),A(.020f,.039f,.039f),A(.024f,.001f,.001f)},giro:eje);
        Perfil(Metal,cabeza,new[]{A(.22f,.177f,.159f),A(.245f,.181f,.165f),A(.267f,.18f,.162f)},133,286,giro:inclinacion);
        for(int i=0;i<9;i++)
        {
            float y=.076f+i*.015f;
            Vector3 a=cabeza+inclinacion*new Vector3(.022f,y,Mathf.Lerp(.121f,.151f,i/8f));
            Varilla(Oscuro,a,a+inclinacion*new Vector3(.019f,.014f,0),.006f);
        }
        // Mentonera de chapa remachada. La abertura conserva la lona y el
        // hilván de la cara a la vista bajo la óptica del lado contrario.
        Perfil(Metal,cabeza,new[]{A(.014f,.072f,.084f),A(.065f,.116f,.122f),
            A(.133f,.159f,.150f),A(.185f,.166f,.156f)},-28,105,giro:inclinacion);
        for(int i=0;i<5;i++)
        {
            float t=(3+i*15)*Mathf.Deg2Rad;
            Junta(cabeza+inclinacion*new Vector3(.163f*Mathf.Cos(t),.165f,.154f*Mathf.Sin(t)),.009f);
        }
        Perfil(Abrigo,new Vector3(-.012f,1.01f,0),new[]{A(-.065f,.185f,.161f),A(.045f,.139f,.133f),
            A(.14f,.164f,.16f)},104,249,.05f);
        // Hombrera armada con capas de paño y un abanico de agujas.
        Perfil(Abrigo,new Vector3(-.40f,.88f,0),new[]{A(-.17f,.21f,.20f),A(-.08f,.24f,.225f),A(.055f,.23f,.205f),A(.14f,.17f,.16f),A(.17f,.05f,.07f)},pliegue:.08f);

        for(int i=0;i<8;i++)
        {
            Vector3 a=new Vector3(-.23f-i*.025f,.94f,.05f-i*.023f);
            Vector3 b=a+new Vector3(-.095f-i*.009f,.15f+.13f*Mathf.Sin(i*.5f),-.04f);
            Varilla(Metal,a,b,.007f); Junta(b,.018f);
        }
        for(int i=0;i<5;i++) Junta(new Vector3(.20f,.17f+i*.15f,.204f),.019f);
    }
    void Brazo(bool largo)
    {
        float l=largo?1.28f:1.05f;
        Junta(Vector3.zero,.115f);
        Perfil(largo?Abrigo:Lona,Vector3.zero,new[]{A(-l*.47f,.066f,.071f),A(-l*.34f,.102f,.106f),A(-.14f,.13f,.13f),A(-.04f,.10f,.10f)},pliegue:largo?.045f:0);
        Vector3 c=new Vector3(0,-l*.5f,.025f); Junta(c,.082f);
        for(int i=-1;i<=1;i+=2)
            Varilla(Metal,c+Vector3.right*i*.04f,new Vector3(i*.028f,-l*.82f,.12f),.025f);
        Vector3 mano=new Vector3(0,-l*.84f,.13f);
        Perfil(Lona,mano,new[]{A(-.13f,.048f,.039f),A(-.075f,.071f,.051f),A(.025f,.041f,.045f)});
        for(int i=0;i<5;i++)
        {
            Vector3 a=mano+new Vector3((i-2)*.025f,-.105f,.01f);
            Vector3 b=a+new Vector3((i-2)*.012f,-.095f,.04f); Junta(a,.018f);
            Varilla(Laton,a,b,.012f); Varilla(Metal,b,b+new Vector3(-.008f,-.058f,.04f),.009f);
        }
    }
    void Pierna(bool entelada)
    {
        Junta(Vector3.zero,.115f);
        Perfil(entelada?Abrigo:Lona,Vector3.zero,new[]{A(-.48f,.072f,.08f),A(-.34f,.093f,.12f),A(-.13f,.128f,.15f),A(-.04f,.10f,.11f)});
        Junta(new Vector3(0,-.52f,.035f),.085f);
        for(int i=-1;i<=1;i+=2)
            Varilla(Metal,new Vector3(.048f*i,-.55f,.015f),new Vector3(.033f*i,-1.03f,-.03f),.029f);
        Junta(new Vector3(0,-1.005f,-.023f),.057f);
        Varilla(Metal,new Vector3(0,-1.035f,-.025f),new Vector3(0,-1.10f,.064f),.045f);
        if(entelada) Perfil(Abrigo,new Vector3(0,-.56f,.005f),new[]{A(-.25f,.091f,.10f),A(-.14f,.105f,.12f),A(-.015f,.091f,.091f)},125,285,.035f);
        Perfil(Oscuro,new Vector3(0,-1.18f,.07f),new[]{A(0,.095f,.18f),A(.035f,.103f,.19f),A(.095f,.085f,.16f),A(.155f,.058f,.075f)});
    }
    public GameObject Pieza(string nombre,Transform padre,Vector3 p)
    {
        switch(nombre)
        {
            case "Prenda en percha":
                Varilla(Laton,new Vector3(0,.039f,0),new Vector3(0,-.11f,.019f),.014f);
                for(int lado=-1;lado<=1;lado+=2)
                    Varilla(Metal,new Vector3(0,-.11f,0),new Vector3(lado*.30f,-.23f,0),.018f);
                Perfil(Abrigo,Vector3.zero,new[]{A(-1.09f,.34f,.104f),A(-.78f,.29f,.082f),A(-.58f,.235f,.077f),
                    A(-.31f,.249f,.091f),A(-.24f,.317f,.076f),A(-.21f,.28f,.064f),A(-.135f,.076f,.046f)},pliegue:.085f);
                break;
            case "Busto": Torso(); break;
            case "BrazoL": case "BrazoR": Brazo(nombre=="BrazoL"); break;
            case "PiernaL": case "PiernaR": Pierna(nombre=="PiernaR"); break;
            default:
                Varilla(Metal,Vector3.up*.04f,Vector3.up*.95f,.027f);
                for(int i=0;i<3;i++)
                {
                    float ang=i*2*Mathf.PI/3;
                    Varilla(Metal,Vector3.up*.16f,new Vector3(.31f*Mathf.Cos(ang),.028f,.31f*Mathf.Sin(ang)),.026f);
                }
                Forma(Vector3.up*.91f);
                Junta(Vector3.up*1.82f,.069f);
                if(nombre=="Vestido") Perfil(Abrigo,Vector3.up*.91f,new[]{A(-.44f,.35f,.27f),A(.08f,.285f,.205f),A(.32f,.248f,.195f),A(.69f,.373f,.247f),A(.76f,.31f,.217f)},0,360,.055f,true);
                break;
        }
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Carpeta+nombre+".asset");
        if (!mesh) { mesh=new Mesh(); AssetDatabase.CreateAsset(mesh,Carpeta+nombre+".asset"); }
        mesh.Clear(); mesh.name=nombre; mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.subMeshCount=caras.Length;
        for(int i=0;i<caras.Length;i++) mesh.SetTriangles(caras[i],i);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
        vertices.Clear(); uv.Clear(); foreach(var indices in caras) indices.Clear();
        var go=new GameObject(nombre,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(padre,false); go.transform.localPosition=p;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials=materiales;
        return go;
    }
}
