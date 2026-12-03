using UnityEngine;

namespace Knock.MineForgeReforged
{
    [DisallowMultipleComponent]
    public sealed class MineForgeDemo : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private Animator[] stationAnimators;
        [SerializeField] private Sprite[] inventorySprites;
        private readonly string[] names = { "FURNACE", "ANVIL", "IRON DEPOSIT", "MINECART", "BELLOWS", "QUENCH BARREL", "GRINDSTONE", "CASTING STATION" };
        private readonly string[] itemNames = { "Iron ore", "Copper ore", "Coal", "Gold ore", "Iron ingot", "Copper ingot", "Gold ingot", "Steel ingot", "Wood", "Pickaxe", "Hammer", "Tongs", "Sword", "Axe", "Shield", "Nails" };
        private ForgeProduction production;
        private bool paused;
        private bool automatic;
        private float playback = 1f;
        private int selected;
        private int stepFrame;
        private int autoStage;
        private GUIStyle titleStyle, labelStyle, smallStyle, buttonStyle;

        private void Awake()
        {
            production = new ForgeProduction();
            if (sceneCamera == null) sceneCamera = Camera.main;
            if (stationAnimators == null) stationAnimators = new Animator[0];
            if (inventorySprites == null) inventorySprites = new Sprite[0];
        }
        private void Update()
        {
            if (production == null) return;
            FitViewport();
            if (!paused)
            {
                bool completed = production.Tick(Time.unscaledDeltaTime * playback);
                if (completed && automatic) autoStage = (autoStage + 1) % 4;
                if (automatic && !production.IsBusy && !production.TryStart(autoStage)) automatic = false;
            }
            foreach (Animator animator in stationAnimators)
                if (animator != null) animator.speed = paused ? 0f : playback;
        }
        private void OnDisable()
        {
            if (stationAnimators == null) return;
            foreach (Animator animator in stationAnimators)
                if (animator != null) animator.speed = 1f;
        }
        private void FitViewport()
        {
            if (sceneCamera == null || Screen.width <= 0 || Screen.height <= 0) return;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float left = (Screen.width - 1280f * scale) * .5f;
            float bottom = (Screen.height - 720f * scale) * .5f;
            sceneCamera.rect = new Rect(left / Screen.width, bottom / Screen.height, 950f * scale / Screen.width, 720f * scale / Screen.height);
        }
        private void InitStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 27, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(.96f, .89f, .73f);
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            labelStyle.normal.textColor = new Color(.83f, .86f, .88f);
            smallStyle = new GUIStyle(labelStyle) { fontSize = 11 };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = true };
        }
        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color; GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = previous;
        }
        private void Icon(Sprite sprite, Rect target)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect texRect = sprite.rect;
            Texture2D texture = sprite.texture;
            float scale = Mathf.Min(target.width / texRect.width, target.height / texRect.height);
            Rect fit = new Rect(target.center.x - texRect.width * scale * .5f, target.center.y - texRect.height * scale * .5f, texRect.width * scale, texRect.height * scale);
            Rect uv = new Rect(texRect.x / texture.width, texRect.y / texture.height, texRect.width / texture.width, texRect.height / texture.height);
            GUI.DrawTextureWithTexCoords(fit, texture, uv, true);
        }
        private void OnGUI()
        {
            if (production == null) return;
            InitStyles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Vector3 offset = new Vector3((Screen.width - 1280f * scale) * .5f, (Screen.height - 720f * scale) * .5f, 0);
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1));
            Fill(new Rect(0, 0, 950, 88), new Color(.07f, .085f, .11f, .97f));
            GUI.Label(new Rect(23, 15, 905, 38), "MINE & FORGE / REFORGED", titleStyle);
            GUI.Label(new Rect(24, 55, 906, 24), "8 animated stations / 16 inventory icons / production-loop demo / knock", smallStyle);
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4; int row = i / 4;
                float x = 16 + col * 234; float y = row == 0 ? 111 : 407;
                Fill(new Rect(x, y, 218, 28), new Color(.12f, .15f, .18f, .95f));
                GUI.Label(new Rect(x + 9, y + 4, 206, 24), (i + 1).ToString("00") + "  " + names[i], smallStyle);
                if (GUI.Button(new Rect(x, y + 235, 218, 29), selected == i ? "SELECTED / PREVIEW" : "Select animation", buttonStyle)) selected = i;
            }
            Fill(new Rect(955, 0, 325, 720), new Color(.09f, .11f, .14f, 1));
            GUI.Label(new Rect(975, 18, 285, 25), "PRODUCTION WORKBENCH", labelStyle);
            GUI.Label(new Rect(975, 53, 283, 49), "Mine > Smelt > Forge > Quench\nUse each button, or run the automatic cycle.", smallStyle);
            string[] actions = { "1 / MINE   +2 ore", "2 / SMELT   2 ore + 1 coal", "3 / FORGE   1 ingot + 1 wood", "4 / QUENCH   1 hot blade" };
            for (int s = 0; s < 4; s++)
            {
                bool oldEnabled = GUI.enabled;
                GUI.enabled = !paused && production.CanStart(s);
                if (GUI.Button(new Rect(975, 111 + s * 35, 283, 29), actions[s], buttonStyle)) { automatic = false; production.TryStart(s); }
                GUI.enabled = oldEnabled;
            }
            Fill(new Rect(975, 261, 283, 9), new Color(.2f, .23f, .27f));
            Fill(new Rect(975, 261, 283 * (float)production.Progress, 9), new Color(.86f, .53f, .2f));
            GUI.Label(new Rect(975, 279, 283, 44), production.Message, smallStyle);
            GUI.Label(new Rect(975, 324, 283, 60), "Ore " + production.Ore + "   Coal " + production.Coal + "   Wood " + production.Wood + "\nIngots " + production.Ingots + "   Hot " + production.HotBlades + "   Swords " + production.FinishedBlades, labelStyle);
            if (GUI.Button(new Rect(975, 391, 137, 29), automatic ? "Stop auto" : "Auto cycle", buttonStyle)) { automatic = !automatic; autoStage = production.HotBlades > 0 ? 3 : production.Ingots > 0 ? 2 : production.Ore >= 2 ? 1 : 0; }
            if (GUI.Button(new Rect(1121, 391, 137, 29), "Reset demo", buttonStyle)) { production.Reset(); automatic = false; autoStage = 0; paused = false; stepFrame = 0; }
            if (GUI.Button(new Rect(975, 431, 137, 29), paused ? "Resume" : "Pause", buttonStyle)) paused = !paused;
            if (GUI.Button(new Rect(1121, 431, 137, 29), "Frame +", buttonStyle))
            {
                paused = true; stepFrame = (stepFrame + 1) % 4;
                if (selected < stationAnimators.Length && stationAnimators[selected] != null)
                { Animator a = stationAnimators[selected]; a.speed = 0; a.Play("Loop", 0, stepFrame / 4f); a.Update(0); }
            }
            GUI.Label(new Rect(975, 471, 283, 23), "Playback speed: " + playback.ToString("0.00") + "x", smallStyle);
            playback = GUI.HorizontalSlider(new Rect(977, 503, 277, 18), playback, .25f, 2f);
            GUI.Label(new Rect(975, 531, 283, 24), "INVENTORY ART / 16 ICONS", smallStyle);
            for (int i = 0; i < inventorySprites.Length && i < 16; i++)
            {
                int col = i % 8, row = i / 8;
                Rect r = new Rect(977 + col * 35, 565 + row * 43, 30, 35);
                Icon(inventorySprites[i], r);
                if (r.Contains(Event.current.mousePosition)) GUI.Label(new Rect(975, 652, 283, 22), itemNames[i], smallStyle);
            }
            GUI.Label(new Rect(975, 686, 283, 24), "KNOCK / AI-assisted artwork / Built-in 2D", smallStyle);
            GUI.matrix = previous;
        }
    }
}
