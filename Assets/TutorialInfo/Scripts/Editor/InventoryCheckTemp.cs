using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Obj=UnityEngine.Object;

[InitializeOnLoad]
public static class InventoryCheckTemp {
 const string Dir="Temp/InventoryChecks/";
 const string Flag="SuperiorPrimates.InventoryCheck";
 static int count,errors;
 static Keyboard kb; static Mouse mouse;
 static InventoryController ctl;
 static InventoryUI ui;
 static PlayerInteraction player;
 static PlayerHealth hp;
 static AmmoHUD hud;
 static Vector2 last;
 static void Log(string s)=>File.AppendAllText(Dir+"result.txt",s+Environment.NewLine);
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Log("OK "+s);count++;}
 static InventoryCheckTemp(){
  EditorApplication.update+=CheckMarker;
  EditorApplication.playModeStateChanged+=state=>{
   if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag,false)){
    SessionState.SetBool(Flag,false);
    Application.logMessageReceived+=Error;
    player=Obj.FindAnyObjectByType<PlayerInteraction>();
    if(player==null){Finish("FAIL no player");return;}
    player.StartCoroutine(Run());
   }
  };
 }
 static void CheckMarker(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Dir+"run"))return;
  File.Delete(Dir+"run");
  File.WriteAllText(Dir+"result.txt","Starting "+SceneManager.GetActiveScene().name+"\n");
  if(SceneManager.GetActiveScene().name!="SPScene")return;
  SessionState.SetBool(Flag,true);
  EditorApplication.EnterPlaymode();
 }
 static void Error(string s,string stack,LogType type){
  if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors++;Log("ERROR "+s+"\n"+stack);}
 }
 static void Finish(string status){
  Application.logMessageReceived-=Error;
  if(kb!=null && kb.added)InputSystem.RemoveDevice(kb);
  if(mouse!=null && mouse.added)InputSystem.RemoveDevice(mouse);
  Log(status+" ("+count+" checks, "+errors+" runtime errors)");
  EditorApplication.ExitPlaymode();
 }
 static IEnumerator Run(){
  var stack=new Stack<IEnumerator>();stack.Push(Cases());
  while(stack.Count>0){
   object value;
   try{
    if(!stack.Peek().MoveNext()){stack.Pop();continue;}
    value=stack.Peek().Current;
    if(value is IEnumerator nested){stack.Push(nested);continue;}
   }catch(Exception e){Finish("FAIL "+e);yield break;}
   yield return value;
  }
  Finish(errors==0?"PASS":"FAIL errors");
 }
 static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
 static ItemDefinition Def(string path)=>AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Items/Data/"+path+".asset");
 static WorldItemPickup Prefab(string name)=>Obj.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Items/Pickups/"+name+"Pickup.prefab"),new Vector3(200,0,200),Quaternion.identity).GetComponent<WorldItemPickup>();
 static WorldItemPickup Dropped(string name)=>Obj.FindObjectsByType<WorldItemPickup>().Single(p=>p.name==name+" (Dropped)");
 static InventoryItemUI View(ItemInstance item)=>ui.GetComponentsInChildren<InventoryItemUI>().Single(v=>v.Item==item);
 static Vector2 ScreenPoint(RectTransform rect,Vector2 p)=>RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(p));
 static Vector2 Center(ItemInstance item){
  var r=(RectTransform)View(item).transform;
  return ScreenPoint(r,r.rect.center);
 }
 static IEnumerator KeyTap(Key key){
  InputSystem.QueueStateEvent(kb,new KeyboardState(key)); yield return null;yield return null;
  InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;yield return null;
 }
 static IEnumerator Point(Vector2 pos,ushort buttons=0){
  InputSystem.QueueStateEvent(mouse,new MouseState{position=pos,delta=pos-last,buttons=buttons});
  last=pos;
  yield return null;yield return null;yield return null;
 }
 static IEnumerator Click(ItemInstance item, ushort buttons){
  var center = Center(item);
  yield return Point(center);
  yield return Point(center, buttons);
  yield return Point(center);
 }
 static void GridValid(Inventory g,string msg){
  for(int y=0;y<g.Height;y++)for(int x=0;x<g.Width;x++){
   var p=new Vector2Int(x,y);
   var expected=g.Items.SingleOrDefault(i=>new RectInt(i.inventoryPosition,i.GetRotatedSize()).Contains(p));
   if(g.GetPos(p)!=expected)throw new Exception("Bad grid at "+p+" / "+msg);
  }
  Check(true,msg);
 }
 static IEnumerator Cases(){
  yield return new WaitForSecondsRealtime(.6f);
  foreach (var popup in Obj.FindObjectsByType<DialoguePopup>()) {
   var continueButton = Get<Button>(popup, "continueButton");
   while (DialoguePopup.IsOpen && !continueButton.IsInteractable())
    yield return null;
   popup.Continue();
  }
  yield return new WaitForSecondsRealtime(.3f);
  ctl=Obj.FindAnyObjectByType<InventoryController>();
  hp=Obj.FindAnyObjectByType<PlayerHealth>();
  ui=Obj.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
  hud=Obj.FindAnyObjectByType<AmmoHUD>(FindObjectsInactive.Include);
  var inv=ctl.Inventory;
  var pistol=Def("Guns/Pistol");var shotgun=Def("Guns/Shotgun");var key=Def("KeyItems/Key");var ammo=Def("Ammo/AmmoShotgun");
  var controls=AssetDatabase.LoadAssetAtPath<ControlsData>("Assets/Menus/Controls.asset").sections.Single(s=>s.heading=="Inventory").rows;
  Check(controls.Any(r => r.action == "Drop item" && r.keys.Contains(Key.D)) &&
        controls.Any(r => r.action == "Rotate item" && r.keys.Contains(Key.R)) &&
        controls.Any(r => r.action == "Use health item" && r.keys.Contains(Key.E) &&
                          r.mouse == ControlsData.MouseInput.LeftOrRightButton), "Controls menu bindings");
  var tight=new Inventory(4,3);
  var longItem=new ItemInstance{def=shotgun,inventoryRotation=Rotation.Rotation90};
  Check(tight.AddItem(longItem)&&longItem.GetRotatedSize()==new Vector2Int(4,2),"alternate orientation fits when collecting");
  Check(!tight.RotateItem(longItem)&&longItem.GetRotatedSize()==new Vector2Int(4,2),"impossible rotation leaves orientation unchanged");
  GridValid(tight,"blocked rotation preserves cells");
  tight.ExpandGrid();
  Check(tight.MoveItem(longItem,new Vector2Int(1,2)) && tight.RotateItem(longItem)&&longItem.inventoryPosition.y==0,"edge rotation shifts inward");
  GridValid(tight,"expanded grid has no stale cells");
  Check(!PauseMenu.IsGameplayFrozen&&inv.Width==3&&inv.Height==2,"play starts with 3 by 2 inventory");
  kb=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();kb.MakeCurrent();mouse.MakeCurrent();
  yield return null;
  Check(Prefab("Pistol").TryPickup(ctl),"pistol pickup");
  ItemInstance pi=ctl.FindItem("Pistol");
  var pistolGun=hud.gunAmmo;
  Check(pi!=null&&pistolGun!=null&&pi.unlocksWeapon,"pistol equipped");
  int oldAmmo=pistolGun.currentAmmo;
  Check(Prefab("Health").TryPickup(ctl),"full health stores a pack");
  var pack=ctl.FindItem("Health Pack");
  Check(pack!=null&&pack.healAmount==25,"stored heal amount");
  Check(ctl.TryAddItem(key),"fill final cell with key");
  var extra=Prefab("Health");
  Check(!extra.TryPickup(ctl)&&extra.isActiveAndEnabled,"full inventory leaves health on ground");
  hp.DamagePlayer(5);
  Check(extra.TryPickup(ctl)&&Get<int>(hp,"health")==hp.maxHealth&&ctl.FindItem("Health Pack")==pack,"injured pickup heals immediately even with full inventory");
  yield return KeyTap(Key.Tab);
  Check(ui.isActiveAndEnabled&&Time.timeScale==0,"Tab opens inventory");
  yield return Point(Center(pi));
  Log("hover "+Get<InventoryItemUI>(ui,"hovered")+" at "+Center(pi)+" pointer "+Mouse.current.position.ReadValue()+" focus "+Application.isFocused+" event "+EventSystem.current);
  yield return KeyTap(Key.R);
  Check(pi.inventoryRotation==Rotation.Rotation90 && Mathf.Abs(Mathf.DeltaAngle(View(pi).GetComponentInChildren<Image>().transform.localEulerAngles.z,-90))<.01f,"R on hovered pistol rotates icon");
  yield return Click(pack, 1);
  Check(ctl.FindItem("Health Pack") == pack, "left click at full health keeps pack");
  yield return Click(pack, 2);
  Check(ctl.FindItem("Health Pack")==pack,"right click at full health keeps pack");
  yield return Point(Center(pack));
  yield return KeyTap(Key.E);
  Check(ctl.FindItem("Health Pack")==pack,"E at full health keeps pack");
  Physics.SyncTransforms();
  Log("Player "+player.transform.position+" forward "+player.transform.forward+" drop available "+player.TryGetDropPosition(out Vector3 pt)+" "+pt);
  yield return KeyTap(Key.D);
  Check(ctl.FindItem("Health Pack")==null,"D drops hovered health");
  var ground= Dropped("Health Pack");
  Check(ground.GetComponentInChildren<SpriteRenderer>().sprite==pack.def.itemIcon&&ground.GetComponent<Collider>().isTrigger,"dropped pickup has matching sprite and trigger");
  Check(ground.TryPickup(ctl),"full health can pick dropped pack back up");
  pack=ctl.FindItem("Health Pack");
  hp.DamagePlayer(30);
  yield return Point(Center(ctl.FindItem("Key")));
  yield return KeyTap(Key.E);
  Check(Get<int>(hp,"health")==hp.maxHealth-30&&ctl.FindItem("Health Pack")==pack,"E over a key leaves the pack alone");
  yield return Point(Center(pack));
  yield return KeyTap(Key.E);
  Check(Get<int>(hp,"health")==hp.maxHealth-5&&ctl.FindItem("Health Pack")==null,"E restores original 25 HP and consumes one hovered pack");
  var fromWorld=Prefab("Health");Check(fromWorld.TryPickup(ctl)&&Get<int>(hp,"health")==hp.maxHealth,"healing clamps to max");
  Check(Prefab("Health").TryPickup(ctl), "store a pack for left click");
  pack = ctl.FindItem("Health Pack");
  hp.DamagePlayer(5);
  var packCenter = Center(pack);
  yield return Point(packCenter);
  yield return Point(packCenter, 1);
  yield return Point(new Vector2(20, 20), 1);
  Check(Get<InventoryItemUI>(ui, "dragged") == View(pack), "left drag starts on a health pack while injured");
  yield return Point(packCenter, 1);
  yield return Point(packCenter);
  Check(Get<int>(hp, "health") == hp.maxHealth - 5 && ctl.FindItem("Health Pack") == pack,
        "releasing a drag over the pack keeps it and leaves health unchanged");
  yield return Click(pack, 1);
  Check(Get<int>(hp, "health") == hp.maxHealth && ctl.FindItem("Health Pack") == null,
        "left click heals up to maximum health and consumes the pack");
  Check(Prefab("Health").TryPickup(ctl),"store another pack for right click");
  hp.DamagePlayer(5);
  yield return Click(ctl.FindItem("Health Pack"), 2);
  Check(Get<int>(hp,"health")==hp.maxHealth&&ctl.FindItem("Health Pack")==null,"right click still heals and consumes one pack");
  // Release over a different item in the same frame as D.
  var keyCenter = Center(ctl.FindItem("Key"));
  yield return Point(keyCenter);
  yield return Point(keyCenter, 1);
  yield return Point(new Vector2(20, 20), 1);
  InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
  yield return Point(Center(pi));
  InputSystem.QueueStateEvent(kb, new KeyboardState());
  yield return null;
  Check(ctl.FindItem("Key") == null && ctl.FindItem("Pistol") == pi,
        "D on mouse release drops the dragged key and keeps the item under the cursor");
  var groundKey=Dropped("Key");
  Physics.SyncTransforms();
  var cam=Camera.main;
  var delta=groundKey.transform.position-cam.transform.position;
  Log("eye "+cam.transform.position+" target "+groundKey.transform.position+" hits "+string.Join(", ",Physics.RaycastAll(cam.transform.position,delta,3f).Select(h=>h.collider.name+" "+h.distance)));
  yield return KeyTap(Key.Tab);
  var look=cam.GetComponent<MouseLook>();look.enabled=false;
  Quaternion camRot=cam.transform.rotation;cam.transform.forward=delta;Physics.SyncTransforms();
  var actual=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
  Log("actual hits "+string.Join(", ",Physics.RaycastAll(actual,3f).Select(h=>h.collider.name+" "+h.distance)));
  Check(Physics.Raycast(actual,out var hit,3f)&&hit.collider.GetComponentInParent<WorldItemPickup>()==groundKey,"drop is reachable with interaction ray");
  yield return KeyTap(Key.E);
  cam.transform.rotation=camRot;look.enabled=true;
  Check(ctl.FindItem("Key")!=null,"E picks dropped key back up");
  ctl.UseKey(ctl.FindItem("Key"));Check(ctl.FindItem("Key")==null,"recovered key can still be used");
  yield return KeyTap(Key.D);
  Check(ctl.FindItem("Pistol")==pi,"gameplay D does not drop items");
  yield return KeyTap(Key.Tab);
  yield return Point(Center(pi));
  yield return KeyTap(Key.D);
  Check(ctl.FindItem("Pistol")==null&&hud.gunAmmo==null,"dropping last weapon clears equipped slot and HUD");
  var groundPistol=Dropped("Pistol");
  Check(groundPistol.TryPickup(ctl)&&hud.gunAmmo==pistolGun&&pistolGun.currentAmmo==oldAmmo,"picking weapon back up restores slot and loaded count");
  pi=ctl.FindItem("Pistol");
  Check(pi.inventoryRotation==Rotation.Rotation90,"drop and pickup preserve rotation");

  var ammoPickup=Prefab("Ammo");
  Check(ammoPickup.TryPickup(ctl),"ammo pickup");
  var stacks=inv.Items.Where(i=>i.def==ammo).ToArray();
  Check(stacks.Length==2&&stacks.Sum(i=>i.stackQuantity)==6,"ammo splits into 5 and 1");
  var full=stacks.Single(i=>i.stackQuantity==5);
  yield return Point(Center(full));yield return KeyTap(Key.D);
  var loose=Dropped("Shotgun Ammo");
  Check(ctl.TryAddItem(key)&&loose.TryPickup(ctl)&&loose.isActiveAndEnabled&&inv.Items.Where(i=>i.def==ammo).Sum(i=>i.stackQuantity)==5,"dropped stack partially merges when grid is full");
  Check(!loose.TryPickup(ctl),"full ammo stacks cannot duplicate remainder");
  ctl.UseKey(ctl.FindItem("Key"));
  Check(loose.TryPickup(ctl)&&inv.Items.Where(i=>i.def==ammo).Sum(i=>i.stackQuantity)==6,"leftover ammo remains collectible");
  foreach(var stack in inv.Items.Where(i=>i.def==ammo).ToArray())inv.RemoveItem(stack);
  ctl.ExpandGrid();ctl.ExpandGrid();
  Check(inv.MoveItem(pi,new Vector2Int(3,2)),"place pistol in lower right");
  ui.RefreshItems();
  var sgSource=Obj.FindObjectsByType<WorldItemPickup>().FirstOrDefault(p=>p.ItemDefinition==shotgun);
  if(sgSource==null){
   WorldItemPickup.SpawnDropped(new ItemInstance{def=shotgun,unlocksWeapon=true},new Vector3(200,0,200));
   sgSource=Dropped("Shotgun");
  }
  Check(sgSource.TryPickup(ctl)&&hud.gunAmmo!=pistolGun,"shotgun pickup selects second slot");
  var sg=ctl.FindItem("Shotgun");
  Check(sg.GetRotatedSize()==new Vector2Int(4,2),"shotgun begins horizontal");
  yield return null;
  Vector2 start=Center(sg);
  RectTransform panel=(RectTransform)View(sg).transform.parent;
  Vector2 dest=ScreenPoint(panel,new Vector2(1,-2)*ui.CellSize);
  yield return Point(start);yield return Point(start,1);yield return Point(dest,1);
  Check(Get<InventoryItemUI>(ui,"dragged")==View(sg),"actual left drag begins");
  yield return KeyTap(Key.R);
  Check(((RectTransform)View(sg).transform).sizeDelta==new Vector2(2,4)*ui.CellSize && sg.inventoryRotation==Rotation.Rotation0,"drag previews rotated footprint without changing occupied cells");
  yield return Point(dest);
  Check(sg.inventoryRotation==Rotation.Rotation90&&sg.inventoryPosition==Vector2Int.zero,"release commits rotated shotgun at destination");
  GridValid(inv,"drag commits correct cells");
  start=Center(sg);
  dest=ScreenPoint(panel,new Vector2(3,-3)*ui.CellSize);
  yield return Point(start);yield return Point(start,1);yield return Point(dest,1);yield return KeyTap(Key.R);
  Check(View(sg).GetComponentInChildren<Image>().color.g<.5f,"invalid drag is tinted");
  yield return Point(dest);
  Check(sg.inventoryRotation==Rotation.Rotation90&&sg.inventoryPosition==Vector2Int.zero&&View(sg).GetComponentInChildren<Image>().color==Color.white,"invalid release restores position, orientation and color");
  GridValid(inv,"invalid drag does not overwrite pistol");
  yield return Point(start);yield return Point(start,1);yield return Point(dest,1);yield return KeyTap(Key.R);
  yield return KeyTap(Key.Tab);yield return Point(dest);yield return KeyTap(Key.Tab);
  Check(sg.inventoryRotation==Rotation.Rotation90&&((RectTransform)View(sg).transform).sizeDelta==new Vector2(2,4)*ui.CellSize,"closing while dragging cancels preview");
  start=Center(sg);
  yield return Point(start);
  yield return Point(start, 1);
  yield return Point(dest, 1);
  yield return KeyTap(Key.D);
  Check(mouse.leftButton.isPressed && ctl.FindItem("Shotgun") == null && Get<InventoryItemUI>(ui, "dragged") == null,
        "D drops immediately and clears the drag while left is still held");
  yield return Point(dest);
  Check(ctl.FindItem("Shotgun")==null&&ctl.FindItem("Pistol")==pi&&hud.gunAmmo==pistolGun,"D during drag drops only the held weapon and equips remaining one");
  yield return KeyTap(Key.Tab);yield return KeyTap(Key.Digit2);
  Check(hud.gunAmmo==pistolGun,"dropped slot cannot be selected");
  Check(Dropped("Shotgun").TryPickup(ctl)&&hud.gunAmmo!=pistolGun,"recovered shotgun re-equips");
  Check(Prefab("Pistol").TryPickup(ctl),"duplicate pistol pickup");
  Check(ctl.TryDropItem(pi),"drop one of two pistols");
  yield return KeyTap(Key.Digit1);
  Check(hud.gunAmmo==pistolGun,"other copy keeps slot unlocked");
  GridValid(inv,"final grid consistency");
 }
}

