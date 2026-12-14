using GlobalEnums;
using Binding = BossSequenceController.ChallengeBindings;
using InControl;
using UnityEngine;

namespace BellheartArena
{
    internal sealed partial class Arena
    {
        bool menu, prompt, closeRequested;
        PlayMakerFSM bench;
        bool seatedMenu;
        float seatRequestUntil;
        Duel leavingBenchFor;
        string guidance;
        int index;
        const int Rows = 9;
        float previousTime;
        bool pauseAllowed, oldCursor;
        CursorLockMode oldLock;
        static InputDevice Pad => GM.inputHandler.gameController ?? InputDevice.Null;
        static bool PadMode => GM.inputHandler.lastActiveController == BindingSourceType.DeviceBindingSource;
        static bool TogglePressed => Input.GetKeyDown(KeyCode.F8) ||
            (Pad.LeftStickButton.IsPressed && Pad.RightStickButton.IsPressed &&
            (Pad.LeftStickButton.WasPressed || Pad.RightStickButton.WasPressed));

        // 原版每帧会锁定鼠标。在试炼菜单内保持鼠标自由，退出时恢复原状态。
        static bool HallClosed() => !self || !self.menu;

        void LateUpdate()
        {
            // 开场即受致命伤时，原版会在黑幕上方补播迟到的首领标题。
            if (hiddenHero && AreaTitle.Instance is AreaTitle title && title && title.gameObject.activeSelf)
                title.gameObject.SetActive(false);
            // 在恢复暂停键前让原版处理完本帧的 Esc。
            if (closeRequested) CloseMenu();
        }

        void TownInput(bool toggle = false)
        {
            if (veil > 0) veil = Mathf.Clamp01(1 - (Time.realtimeSinceStartup - revealAt) / .55f);
            prompt = false;
            guidance = null;
            if (menu)
            {
                var pad = Pad;
                if (toggle || TogglePressed || Input.GetKeyDown(KeyCode.Escape) || pad.Action2.WasPressed) { closeRequested = true; return; }
                if (Input.GetKeyDown(KeyCode.UpArrow) || pad.DPadUp.WasPressed || pad.LeftStickUp.WasPressed) Select(index - 1);
                if (Input.GetKeyDown(KeyCode.DownArrow) || pad.DPadDown.WasPressed || pad.LeftStickDown.WasPressed) Select(index + 1);
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.mouseScrollDelta.y > 0 || pad.DPadLeft.WasPressed || pad.LeftStickLeft.WasPressed) Page(-1);
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.mouseScrollDelta.y < 0 || pad.DPadRight.WasPressed || pad.LeftStickRight.WasPressed) Page(1);
                if (Input.GetKeyDown(KeyCode.Alpha1) || pad.LeftBumper.WasPressed) bindings ^= Binding.Shell;
                if (Input.GetKeyDown(KeyCode.Alpha2) || pad.LeftTrigger.WasPressed) bindings ^= Binding.Charms;
                if (Input.GetKeyDown(KeyCode.Alpha3) || pad.RightTrigger.WasPressed) bindings ^= Binding.Soul;
                if (Input.GetKeyDown(KeyCode.Alpha4) || pad.RightBumper.WasPressed) bindings ^= Binding.Nail;
                if (Input.GetKeyDown(KeyCode.Alpha0) || pad.Action4.WasPressed) bindings = Binding.None;
                if (Input.GetKeyDown(KeyCode.Return) || pad.Action1.WasPressed) Challenge();
                return;
            }
            if (GM.IsInSceneTransition || GM.GetSceneNameString() != Home || GM.GameState != GameState.PLAYING ||
                GM.isPaused || GM.playerData.isInventoryOpen || Time.timeScale <= 0)
            {
                leavingBenchFor = null;
                seatRequestUntil = 0;
                return;
            }
            var p = GM.playerData;
            if (leavingBenchFor != null)
            {
                // 起身时原版还会处理存档和控制权。等人物真正落地后再快照。
                if (Time.realtimeSinceStartup >= seatRequestUntil || !bench) leavingBenchFor = null;
                else if (!p.atBench && !p.disablePause && Hero.CanInteract() && !Busy)
                {
                    var target = leavingBenchFor;
                    leavingBenchFor = null;
                    seatRequestUntil = 0;
                    Begin(target);
                }
                return;
            }
            if (!p.atBench && (p.disablePause || !Hero.CanInteract())) return;
            var pos = Hero.transform.position;
            if (Mathf.Abs(pos.x - 68.91f) >= 6 || Mathf.Abs(pos.y - 7.8f) >= 3)
            {
                if (Time.realtimeSinceStartup < welcomeUntil) guidance = "L'écho s'est éveillé  ·  Allez au banc, à droite";
                return;
            }
            if (!Unlocked(GM.sceneData))
            {
                guidance = "Allez au tableau des souhaits, à gauche  ·  Acceptez « Pacte de l'écho »";
                return;
            }
            toggle |= TogglePressed;
            if (p.atBench)
            {
                if (!bench) bench = GameObject.Find("RestBench")?.LocateMyFSM("Bench Control");
                // 刚坐下时输入一次也有效，等存档和坐下动画结束再打开。
                if (toggle) seatRequestUntil = Time.realtimeSinceStartup + 5f;
                if (!bench || bench.ActiveStateName != "Resting" || p.disablePause) return;
                toggle |= Time.realtimeSinceStartup < seatRequestUntil;
            }
            else seatRequestUntil = 0;
            prompt = !Busy;
            if (prompt && toggle) OpenMenu();
        }
        void OpenMenu()
        {
            if (menu || !Unlocked(GM.sceneData)) return;
            seatedMenu = GM.playerData.atBench;
            if (seatedMenu && (!bench || bench.ActiveStateName != "Resting")) return;
            PrepareMenu();
            seatRequestUntil = 0;
            welcomeUntil = 0;
            guidance = null;
            menu = true;
            prompt = false;
            pauseAllowed = GM.inputHandler.PauseAllowed;
            GM.inputHandler.PreventPause();
            // 休息中的方向键、跳跃等本来会让角色起身。用长椅自身的让出控制事件暂停监听。
            if (seatedMenu) bench.SendEvent("BENCH RELINQUISH CONTROL");
            else Hero.RelinquishControl();
            previousTime = Time.timeScale;
            GM.SetTimeScale(0);
            oldCursor = Cursor.visible;
            oldLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        void CloseMenu()
        {
            if (!menu) return;
            closeRequested = menu = false;
            Cursor.lockState = oldLock;
            Cursor.visible = oldCursor;
            GM.SetTimeScale(previousTime);
            if (pauseAllowed) GM.inputHandler.AllowPause();
            if (seatedMenu)
            {
                if (bench) bench.SendEvent("BENCH REGAIN CONTROL");
                seatedMenu = false;
            }
            else if (Hero) Hero.RegainControl();
        }
        void Challenge()
        {
            if (!menu || Busy) return;
            bool seated = seatedMenu;
            CloseMenu();
            if (!seated) Begin(Duel.All[index]);
            else if (bench)
            {
                leavingBenchFor = Duel.All[index];
                seatRequestUntil = Time.realtimeSinceStartup + 6f;
                bench.SendEvent("GET UP");
            }
        }
        void Select(int i) => index = (i + Duel.All.Length) % Duel.All.Length;
        void Page(int step)
        {
            int pages = (Duel.All.Length + Rows - 1) / Rows;
            index = ((index / Rows + step + pages) % pages) * Rows;
        }
    }
}
