using UnityEngine;
namespace CorruptStateRP {
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController:MonoBehaviour{
 public float walkSpeed=5.5f,runSpeed=8.5f,gravity=22f,jumpForce=7f;
 CharacterController cc; Vector2 input; bool running; float verticalVelocity;
 public bool WeaponEquipped{get;private set;} public bool Aiming{get;private set;} public bool InCover{get;private set;} public bool Sleeping{get;private set;} public int WeaponSlot{get;private set;}
 void Awake(){
  cc=GetComponent<CharacterController>();
  cc.height=1.8f; cc.radius=.32f; cc.center=new Vector3(0,.9f,0);
  string selected=PlayerPrefs.GetString("CSRP_SELECTED_CHARACTER","male_01");
  bool female=selected.StartsWith("female_",System.StringComparison.OrdinalIgnoreCase);
  string resource=female?"Generated3D/female":"Generated3D/citizen";
  var v=Resources.Load<GameObject>(resource);
  if(v==null)throw new System.InvalidOperationException("Required selected avatar prefab is missing: Resources/"+resource);
  var avatar=Instantiate(v,transform);
  int variant=1;
  var parts=selected.Split('_');
  if(parts.Length>1)int.TryParse(parts[1],out variant);
  Color[] palette=female
   ? new[]{new Color(.77f,.35f,.42f),new Color(.40f,.48f,.75f),new Color(.30f,.57f,.49f),new Color(.68f,.49f,.30f),new Color(.49f,.35f,.64f),new Color(.42f,.42f,.45f)}
   : new[]{new Color(.83f,.68f,.54f),new Color(.40f,.55f,.72f),new Color(.28f,.34f,.43f),new Color(.62f,.42f,.28f),new Color(.24f,.48f,.38f),new Color(.55f,.31f,.32f)};
  Color tint=palette[Mathf.Clamp(variant-1,0,palette.Length-1)];
  foreach(var renderer in avatar.GetComponentsInChildren<Renderer>(true))
   foreach(var material in renderer.materials)
    if(material.HasProperty("_BaseColor")){var c=material.GetColor("_BaseColor");material.SetColor("_BaseColor",Color.Lerp(c,tint,.38f));}
    else if(material.HasProperty("_Color"))material.color=Color.Lerp(material.color,tint,.38f);
 }
 public void SetMoveInput(Vector2 v,bool r){input=v;running=r&&!Sleeping;}
 public void Jump(){if(cc.isGrounded&&!Sleeping)verticalVelocity=jumpForce;}
 public void ToggleWeapon(){WeaponEquipped=!WeaponEquipped;if(!WeaponEquipped)Aiming=false;}
 public void SwitchWeapon(int slot){WeaponSlot=Mathf.Max(0,slot);WeaponEquipped=true;}
 public void ToggleAim(){if(WeaponEquipped&&!Sleeping)Aiming=!Aiming;}
 public void ToggleCover(){if(!Sleeping)InCover=!InCover;}
 public void ToggleSleep(){Sleeping=!Sleeping;if(Sleeping){Aiming=false;InCover=false;input=Vector2.zero;}}
 public void Fire(){if(WeaponEquipped&&!Sleeping)Debug.Log("Weapon fire slot "+WeaponSlot);}
 void Update(){
  var d=new Vector3(input.x,0,input.y); if(d.sqrMagnitude>1)d.Normalize();
  var v=d*(running?runSpeed:walkSpeed);
  if(cc.isGrounded&&verticalVelocity<0)verticalVelocity=-.5f;
  verticalVelocity-=gravity*Time.deltaTime; v.y=verticalVelocity; cc.Move(v*Time.deltaTime);
  if(d.sqrMagnitude>.01f&&!Sleeping)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),Time.deltaTime*9);
 }
}
}