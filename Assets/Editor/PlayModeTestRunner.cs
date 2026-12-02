using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace Unity.AI.Assistant.PlayModeTest
{
    [InitializeOnLoad]
    internal static class PlayModeTestRunner
    {
        static int _wait, _stage;
        static bool _started, _done;
        static double _start, _stageStart;
        static readonly List<string> _logs = new List<string>();
        static int _old1, _old2;
        static bool _had1, _had2;
        const string Key1 = "BestScore.Assets/Game/Scenes/Round 1.unity";
        const string Key2 = "BestScore.Assets/Game/Scenes/Round 2.unity";
        static PlayModeTestRunner()
        {
            var state = SessionState.GetString("PlayModeTest.State","Idle");
            if (state == "WaitingForCompile") EditorApplication.delayCall += () => { SessionState.SetString("PlayModeTest.State","EnteringPlayMode"); EditorApplication.playModeStateChanged += OnState; EditorApplication.isPlaying = true; };
            else if (state == "EnteringPlayMode" || state == "InPlayMode")
            {
                if (EditorApplication.isPlaying) { SessionState.SetString("PlayModeTest.State","InPlayMode"); EditorApplication.update += Tick; }
                else EditorApplication.playModeStateChanged += OnState;
            }
        }
        static void OnState(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= OnState;
            SessionState.SetString("PlayModeTest.State","InPlayMode");
            EditorApplication.update += Tick;
        }
        static MonoBehaviour Component(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (c != null && c.GetType().Name == name) return c;
            return null;
        }
        static GameObject Named(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach(var t in root.GetComponentsInChildren<Transform>(true)) if(t.name == name) return t.gameObject;
            return null;
        }
        static object Property(object instance,string name) => instance.GetType().GetProperty(name).GetValue(instance);
        static object Field(object instance,string name) => instance.GetType().GetField(name).GetValue(instance);
        static object Call(object instance,string name,params object[] args) => instance.GetType().GetMethod(name).Invoke(instance,args);
        static void Check(bool value,string message)
        {
            Debug.Log("[Test] " + message + " = " + value);
            if (!value) throw new System.Exception(message);
        }
        static void Capture(string name)
        {
            string path="Assets/Test_"+name+".png";
            ScreenCapture.CaptureScreenshot(path);
            SessionState.SetString("PlayModeTest.ScreenshotPath",path);
            _logs.Add("Screenshot "+path);
        }
        static void Next(int stage) { _stage=stage; _stageStart=EditorApplication.timeSinceStartup; }
        static void Log(string message,string trace,LogType type)
        {
            if(type == LogType.Error || type == LogType.Exception || message.Contains("[Test]")) _logs.Add(type+": "+message);
        }
        static void Tick()
        {
            if(_done || !EditorApplication.isPlaying) return;
            if(++_wait < 12) return;
            try
            {
                if(!_started)
                {
                    _started=true; _start=_stageStart=EditorApplication.timeSinceStartup;
                    Application.logMessageReceived += Log;
                    _had1=PlayerPrefs.HasKey(Key1);_had2=PlayerPrefs.HasKey(Key2);_old1=PlayerPrefs.GetInt(Key1);_old2=PlayerPrefs.GetInt(Key2);
                    var menu=Component("MainMenuController");Check(menu != null,"Menu exists");
                    var configType=menu.GetType().Assembly.GetType("FPSGame.GameConfig");
                    var config=configType.GetProperty("Current").GetValue(null);
                    var spawn=Field(config,"enemySpawn");
                    spawn.GetType().GetField("startDelaySeconds").SetValue(spawn,0.4f);
                    spawn.GetType().GetField("spawnIntervalSeconds").SetValue(spawn,0.8f);
                    spawn.GetType().GetField("stopSpawningAfterSeconds").SetValue(spawn,6f);
                    var bossConfig=Field(config,"boss");bossConfig.GetType().GetField("spawnDelaySeconds").SetValue(bossConfig,1f);
                    Check(Named("Menu Commander Handgun01").transform.localScale == Vector3.one,"Menu boss scale is original");
                    var zones=(System.Collections.IList)Call(Field(menu,"catalog"),"GetZones");Check(zones.Count == 2,"Two zones exposed");
                    return;
                }
                double dt=EditorApplication.timeSinceStartup-_stageStart;
                if(EditorApplication.timeSinceStartup-_start > 30) throw new System.Exception("Runtime sequence timed out at stage "+_stage);
                if(_stage==0 && dt>0.7)
                {
                    Capture("Menu");
                    var menu=Component("MainMenuController");Call(menu,"SelectZone","Zone 2");
                    Check(!Named("Deploy").GetComponent<UnityEngine.UI.Button>().interactable,"Upcoming zone cannot deploy");
                    Call(menu,"SelectZone","Zone 1");
                    Next(1);
                }
                else if(_stage==1 && dt>0.2)
                {
                    Named("Deploy").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Next(2);
                }
                else if(_stage==2 && SceneManager.GetActiveScene().name=="Round 1" && dt>1.5)
                {
                    var game=Component("GameManager");var spawner=Field(game,"spawner");
                    var prefabs=(System.Collections.IList)Field(spawner,"enemyPrefabs");Check(prefabs.Count==4,"Round 1 has four enemies");
                    for(int i=0;i<4;i++)
                    {
                        var prefab=(MonoBehaviour)prefabs[i];
                        Check((string)Field(prefab,"enemyTypeId")=="Handgun0"+(i+1),"Enemy ID "+(i+1));
                        Check(Field(prefab,"projectilePrefab")!=null && Field(prefab,"muzzleFlashPrefab")!=null,"Enemy effects "+(i+1));
                        var state=Property(prefab,"Health");
                        var collider=prefab.GetComponent<CapsuleCollider>();Check(collider.height>1f,"Enemy collider "+(i+1));
                    }
                    Check(Named("ScorePanel")!=null && !Named("ScorePanel").activeSelf,"Score panel prepared");
                    Next(3);
                }
                else if(_stage==3 && dt>2.5)
                {
                    var game=Component("GameManager");var spawner=Field(game,"spawner");
                    var alive=(System.Collections.IList)Property(spawner,"AliveEnemies");Check(alive.Count>0,"Enemies actually spawned");
                    var enemy=(MonoBehaviour)alive[0];var start=enemy.transform.position;
                    SessionState.SetString("Test.EnemyStart",start.ToString());
                    Check(enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh,"Enemy bound to NavMesh");
                    Call(enemy,"OnShotByPlayer");Check((int)Property(game,"Kills")>=1,"Enemy kill increments score");
                    Capture("HUD");Next(4);
                }
                else if(_stage==4)
                {
                    var game=Component("GameManager");var boss=Property(game,"Boss") as MonoBehaviour;
                    if(boss==null) return;
                    Check(boss.transform.localScale==Vector3.one,"Runtime boss has no enlargement");
                    var health=Property(boss,"Health");Check((float)Property(health,"Current")==20f,"Commander requires 20 hits");
                    var stats=Property(boss,"Stats");Check((float)Field(stats,"bulletDamage")==8f,"Commander damage is 8");
                    Call(boss,"OnShotByPlayer");Check((float)Property(health,"Current")==19f,"Boss hit removes one hit point");
                    Capture("BossHUD");Next(5);
                }
                else if(_stage==5 && dt>0.3)
                {
                    Capture("BossHUD");
                    Check(Named("BossPanel").activeSelf,"Boss health panel visible");
                    Next(50);
                }
                else if(_stage==50 && dt>0.3)
                {
                    var game=Component("GameManager");var boss=Property(game,"Boss");for(int i=0;i<19;i++) Call(boss,"OnShotByPlayer");
                    Check((bool)Property(game,"IsVictory"),"Boss death awards victory");
                    Check(Named("ScorePanel").activeSelf,"Victory score panel visible");
                    Check(Cursor.visible,"Result cursor visible");Next(6);
                }
                else if(_stage==6 && dt>2)
                {
                    Check(SceneManager.GetActiveScene().name=="Round 1","Results do not auto-advance");
                    Capture("Victory");Next(7);
                }
                else if(_stage==7 && dt>0.2)
                {
                    Named("Continue").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Next(8);
                }
                else if(_stage==8 && SceneManager.GetActiveScene().name=="Round 2" && dt>1.5)
                {
                    var game=Component("GameManager");Check(!(bool)Property(game,"HasNextRound"),"Round 2 completes Zone 1");
                    Check(((System.Collections.IList)Field(Field(game,"spawner"),"enemyPrefabs")).Count==4,"Round 2 uses four enemies");
                    var player=Field(game,"player");Call(Property(player,"Health"),"Kill");
                    Check(Named("ScorePanel").activeSelf,"Defeat score panel visible");Next(9);
                }
                else if(_stage==9 && dt>0.5)
                {
                    Capture("Defeat");Next(10);
                }
                else if(_stage==10 && dt>0.2)
                {
                    var keyboard=UnityEngine.InputSystem.Keyboard.current;
                    Check(keyboard!=null,"Keyboard available");
                    Debug.Log("[Test] Keyboard enabled before Escape = " + keyboard.enabled);
                    var game = Component("GameManager");
                    var menuAction = (UnityEngine.InputSystem.InputAction)game.GetType().GetField("_menuAction",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(game);
                    Debug.Log("[Test] Escape action enabled = " + menuAction.enabled + ", controls = " + menuAction.controls.Count + ", manager enabled = " + game.isActiveAndEnabled);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));Next(11);
                }
                else if(_stage==11 && dt>1.5)
                {
                    Debug.Log("[Test] Escape state = " + UnityEngine.InputSystem.Keyboard.current.escapeKey.isPressed + ", enabled = " + UnityEngine.InputSystem.Keyboard.current.enabled + ", active scene = " + SceneManager.GetActiveScene().name);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
                    Check(SceneManager.GetActiveScene().name=="MainMenu","Escape returns to main menu");
                    Check(Cursor.visible,"Menu cursor restored");
                    Finish(true,null);
                }
            }
            catch(System.Exception e) { Finish(false,e.ToString()); }
        }
        static void Finish(bool success,string error)
        {
            _done=true;EditorApplication.update -= Tick;Application.logMessageReceived -= Log;
            if(_had1)PlayerPrefs.SetInt(Key1,_old1);else PlayerPrefs.DeleteKey(Key1);
            if(_had2)PlayerPrefs.SetInt(Key2,_old2);else PlayerPrefs.DeleteKey(Key2);PlayerPrefs.Save();
            SessionState.SetString("PlayModeTest.Result",JsonUtility.ToJson(new Result{success=success,error=error,logs=_logs.ToArray()}));
            SessionState.SetString("PlayModeTest.State","Done");EditorApplication.isPlaying=false;
        }
        [System.Serializable] class Result {public bool success;public string error;public string[] logs;}
    }
}
