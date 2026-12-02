using UnityEngine;
namespace CorruptStateRP {
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController:MonoBehaviour{
 public float walkSpeed=5.5f,runSpeed=8.5f,gravity=22f,jumpForce=7f;
 CharacterController cc; Vector2 input; bool running; float verticalVelocity; Animator avatarAnimator;
 public bool WeaponEquipped{get;private set;} public bool Aiming{get;private set;} public bool InCover{get;private set;} public bool Sleeping{get;private set;} public int WeaponSlot{get;private set;}
 void Awake(){
  cc=GetComponent<CharacterController>();
  cc.height=1.8f; cc.radius=.32f; cc.center=new Vector3(0,.9f,0);
  string selected=PlayerPrefs.GetString("CSRP_SELECTED_CHARACTER","male_01");
  string asset=selected switch{
   "male_01"=>"man-in-hoodie","male_02"=>"man-in-shorts-and-cap","male_03"=>"man-in-flannel-shirt",
   "male_04"=>"older-man-in-cardigan","male_05"=>"man-with-backpack","male_06"=>"man-in-polo-shirt",
   "female_01"=>"woman-in-summer-dress","female_02"=>"woman-in-denim-jacket","female_03"=>"woman-in-oversized-sweater",
   "female_04"=>"woman-in-puffer-jacket","female_05"=>"woman-in-dungarees","female_06"=>"woman-in-tracksuit",
   _=>"man-in-hoodie"
  };
  string resource="Generated3D/"+asset;
  var v=Resources.Load<GameObject>(resource);
  if(v==null)throw new System.InvalidOperationException("Required selected 3D avatar prefab is missing: Resources/"+resource);
  var avatar=Instantiate(v,transform);
  avatarAnimator=avatar.GetComponentInChildren<Animator>();
  if(avatarAnimator==null)Debug.LogWarning("Avatar has no Animator: "+asset);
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
  if(avatarAnimator!=null)avatarAnimator.SetFloat("MoveSpeed",Sleeping?0f:d.magnitude*(running?runSpeed:walkSpeed));
 }
}
}