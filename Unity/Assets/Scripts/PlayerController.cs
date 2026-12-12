using UnityEngine;
namespace CorruptStateRP {
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController:MonoBehaviour{
 public float walkSpeed=5.5f,runSpeed=8.5f,gravity=22f,jumpForce=7f;
 CharacterController cc; Animator animator; Vector2 input; bool running; float verticalVelocity;
 public bool WeaponEquipped{get;private set;} public bool Aiming{get;private set;} public bool InCover{get;private set;} public bool Sleeping{get;private set;} public int WeaponSlot{get;private set;}
 void Awake(){
  cc=GetComponent<CharacterController>();
  cc.height=1.8f; cc.radius=.32f; cc.center=new Vector3(0,.9f,0);
  var selected=PlayerPrefs.GetString("CSRP_SELECTED_CHARACTER","male_01");
  var resource=selected switch {
   "male_01"=>"CorruptState_Male_01_Street",
   "male_02"=>"CorruptState_Male_02_Olive",
   "male_03"=>"CorruptState_Male_03_WhiteTee",
   "male_04"=>"CorruptState_Male_04_Tracksuit",
   "female_01"=>"CorruptState_Female_01_Casual",
   "female_02"=>"CorruptState_Female_02_Tracksuit",
   "female_03"=>"CorruptState_Female_03_Denim",
   "female_04"=>"CorruptState_Female_04_Olive",
   _=>"citizen"
  };
  var prefab=Resources.Load<GameObject>("Generated3D/"+resource);
  if(prefab==null)prefab=Resources.Load<GameObject>("Generated3D/citizen");
  if(prefab==null)throw new System.InvalidOperationException("No player character prefab found in Resources/Generated3D.");
  var visual=Instantiate(prefab,transform);
  CharacterAppearance.ApplySaved(visual);
  animator=visual.GetComponentInChildren<Animator>(true);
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
  if(animator!=null)animator.SetFloat("MoveSpeed",Sleeping?0f:(d.sqrMagnitude<.01f?0f:(running?8.5f:5.5f)));
 }
}
}