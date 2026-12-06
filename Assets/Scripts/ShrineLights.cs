using UnityEngine;
using UnityEngine.UI;

namespace FirstShrine {
 public sealed class ShrineLights : MaskableGraphic {
  public bool moving;
  float clock;
  Vector2 sparkOrigin;
  float burstStart = -2;
  public void Burst(Vector3 worldPoint){
   sparkOrigin=rectTransform.InverseTransformPoint(worldPoint);
   burstStart=clock;
   SetVerticesDirty();
  }
  void Update(){
   if(!moving)return;
   clock+=Time.unscaledDeltaTime;
   SetVerticesDirty();
  }
  protected override void OnPopulateMesh(VertexHelper mesh){
   mesh.Clear();
   float elapsed=clock-burstStart;
   if(moving && elapsed>=0 && elapsed<.48f){
    float t=elapsed/.48f;
    for(int i=0;i<14;i++){
     float angle=2*Mathf.PI*i/14;
     float reach=(i%2==0?60:39)*Mathf.Sin(t*Mathf.PI*.5f);
     Vector2 pos=sparkOrigin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*reach;
     Diamond(mesh,pos,6*(1-t),new Color(1,.80f,.43f,1-t));
    }
   }
   var rect=rectTransform.rect;
   for(int i=0;i<34;i++){
    float phase=i*2.39996f;
    var x=Mathf.Repeat(i*.618034f+Mathf.Sin(clock*.32f+phase)*.015f,1);
    var y=Mathf.Repeat(i*.41421f+clock*(.012f+i%3*.003f),1);
    float glow=.52f+.35f*Mathf.Sin(clock*1.7f+phase);
    var p=new Vector2(rect.xMin+x*rect.width,rect.yMin+y*rect.height);
    Diamond(mesh,p,3+i%4,new Color(1,.83f,.48f,glow*.15f));
    Diamond(mesh,p,1+i%3,new Color(1,.90f,.64f,glow));
   }
  }
  static void Diamond(VertexHelper mesh,Vector2 p,float size,Color c){
   int n=mesh.currentVertCount;
   mesh.AddVert(p+Vector2.up*size,c,Vector2.zero);mesh.AddVert(p+Vector2.right*size*.7f,c,Vector2.zero);
   mesh.AddVert(p+Vector2.down*size,c,Vector2.zero);mesh.AddVert(p+Vector2.left*size*.7f,c,Vector2.zero);
   mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
  }
 }
 public sealed class ShrineDial : MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper mesh){
   mesh.Clear();
   var rect=rectTransform.rect;
   var radii=new Vector2(rect.width*.34f,rect.height*.34f);
   for(int i=0;i<80;i++){
    float a=Mathf.PI*i/40,b=Mathf.PI*(i+1)/40;
    int n=mesh.currentVertCount;
    foreach(float angle in new[]{a,b}){
     var delta=Vector2.Scale(radii,new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)));
     mesh.AddVert(rect.center+delta,CircleColor,Vector2.zero);
     mesh.AddVert(rect.center+delta*.985f,CircleColor,Vector2.zero);
    }
    mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n+1,n+3,n+2);
   }
  }
  static readonly Color CircleColor=new Color(.86f,.71f,.43f,.8f);
 }
}
