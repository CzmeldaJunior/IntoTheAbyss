using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// TEMPORARY, deleted again in the setup commit. Builds the scenes of GDD 6.6 and 6.7 and wires the prefabs.
public static class CharacterCreatorSetup
{
    const string OptionsPath = "Assets/ScriptableObjects/Player/CharacterOptions.asset";
    const string GlowPath = "Assets/UI/Icons/FloorGlow.png";
    static readonly Color Bright = Hex("#ECE9E2"), Grey = Hex("#8F9393"), Dim = Hex("#4A5052"), Red = Hex("#E0483B");
    static readonly Color Amber = Hex("#E8A33A"), Teal = Hex("#4FB0BF");
    static TMP_FontAsset _light, _regular, _medium, _semiBold;
    static Sprite _white, _disc, _background, _glow;

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out Color c); return c; }

    [MenuItem("Tools/Character Creator Setup")]
    public static void Run()
    {
        LoadAssets();
        CharacterOptionsData options = MakeOptions();
        SetupPrefabs();
        BuildCreator(options);
        BuildStash();
        SetupTestingArea(options);
        SetupMainMenu();
        SetupBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("CharacterCreatorSetup done");
    }

    static T Load<T>(string p) where T : Object { T a = AssetDatabase.LoadAssetAtPath<T>(p); if (a == null) throw new System.Exception("Missing " + p); return a; }

    static void LoadAssets()
    {
        _light = Load<TMP_FontAsset>("Assets/UI/Fonts/BarlowCondensed-Light SDF.asset");
        _regular = Load<TMP_FontAsset>("Assets/UI/Fonts/BarlowCondensed-Regular SDF.asset");
        _medium = Load<TMP_FontAsset>("Assets/UI/Fonts/BarlowCondensed-Medium SDF.asset");
        _semiBold = Load<TMP_FontAsset>("Assets/UI/Fonts/BarlowCondensed-SemiBold SDF.asset");
        if (!File.Exists(GlowPath))
        {
            Texture2D t = new Texture2D(256, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 256; x++)
            {
                float r = new Vector2((x + .5f) / 128f - 1f, (y + .5f) / 32f - 1f).magnitude;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - r)));
            }
            File.WriteAllBytes(GlowPath, t.EncodeToPNG());
            AssetDatabase.ImportAsset(GlowPath);
            TextureImporter i = (TextureImporter)AssetImporter.GetAtPath(GlowPath);
            i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.alphaIsTransparency = true; i.mipmapEnabled = false;
            i.SaveAndReimport();
        }
        _glow = Load<Sprite>(GlowPath);
        _white = Load<Sprite>("Assets/UI/Icons/White.png");
        _disc = Load<Sprite>("Assets/UI/Icons/Disc.png");
        _background = Load<Sprite>("Assets/UI/Icons/MenuBackground.png");
    }

    static CharacterOptionsData MakeOptions()
    {
        CharacterOptionsData o = AssetDatabase.LoadAssetAtPath<CharacterOptionsData>(OptionsPath);
        if (o == null) { o = ScriptableObject.CreateInstance<CharacterOptionsData>(); AssetDatabase.CreateAsset(o, OptionsPath); }
        o.skinTones = new[] { Hex("#F0C9A8"), Hex("#D9A27E"), Hex("#B47B57"), Hex("#8A5A3C"), Hex("#5C3A28") };
        EditorUtility.SetDirty(o);
        return o;
    }

    static void Set(Object target, params (string, object)[] values)
    {
        SerializedObject so = new SerializedObject(target);
        foreach ((string name, object v) in values)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) throw new System.Exception(target.GetType().Name + " has no " + name);
            if (v is Color c) p.colorValue = c;
            else if (v is string s) p.stringValue = s;
            else if (v is Object[] a) { p.arraySize = a.Length; for (int i = 0; i < a.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = a[i]; }
            else p.objectReferenceValue = (Object)v;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static (string, object)[] BodyMaterials()
    {
        const string m = "Assets/Models/Player/Materials/Player_";
        return new (string, object)[] { ("_trousersMaterial", Load<Material>(m + "Trousers.mat")), ("_skinMaterial", Load<Material>(m + "Skin.mat")), ("_skinDarkMaterial", Load<Material>(m + "SkinDark.mat")) };
    }

    static void SetupPrefabs()
    {
        foreach (string p in new[] { "Assets/Prefabs/Player1.prefab", "Assets/Prefabs/Player2.prefab" })
        {
            GameObject root = PrefabUtility.LoadPrefabContents(p);
            Set(root.GetComponentInChildren<PlayerAppearance>(true), BodyMaterials());
            PrefabUtility.SaveAsPrefabAsset(root, p);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---- UI helpers. x is measured from the slot's outer edge, y from the top.
    static RectTransform Node(string name, Transform parent, bool right, float x, float y, float w, float h)
    {
        RectTransform r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.gameObject.layer = 5;
        r.SetParent(parent, false);
        float a = right ? 1f : 0f;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(a, 1f);
        r.anchoredPosition = new Vector2(right ? -x : x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static RectTransform Full(string name, Transform parent)
    {
        RectTransform r = Node(name, parent, false, 0, 0, 0, 0);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = Vector2.zero;
        return r;
    }

    static TMP_Text Text(RectTransform r, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static Image Img(RectTransform r, Sprite s, Color c, bool raycast = false)
    {
        Image i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = raycast; return i;
    }

    static LayoutElement Size(RectTransform r, float w, float h)
    {
        LayoutElement e = r.gameObject.AddComponent<LayoutElement>(); e.preferredWidth = e.minWidth = w; e.preferredHeight = e.minHeight = h; return e;
    }

    static CharacterMenuRow Row(string name, Transform parent, bool right, float y, string text, float size, Color player, bool chip)
    {
        RectTransform r = Node(name, parent, right, 110, y, 430, 58);
        Img(r, null, Color.clear, true);
        HorizontalLayoutGroup g = r.gameObject.AddComponent<HorizontalLayoutGroup>();
        g.spacing = 18; g.childAlignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        g.childControlWidth = g.childControlHeight = true; g.childForceExpandWidth = g.childForceExpandHeight = false; g.reverseArrangement = right;
        RectTransform line = Node("SelectedLine", r, right, 0, 0, 46, 3); Img(line, _white, player); Size(line, 46, 3);
        TMP_Text label = Text(Node("Label", r, right, 0, 0, 200, 58), text, _regular, size, Grey, TextAlignmentOptions.Midline);
        Image color = null;
        if (chip) { RectTransform c = Node("Color", r, right, 0, 0, 34, 34); color = Img(c, _white, Color.white); Size(c, 34, 34); }
        CharacterMenuRow row = r.gameObject.AddComponent<CharacterMenuRow>();
        Set(row, ("_label", label), ("_color", color), ("_selectedLine", line.gameObject), ("_normalColor", Grey), ("_selectedColor", Color.white), ("_blockedColor", Dim));
        return row;
    }

    static Canvas MakeCanvas(string name, Camera cam)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        Canvas c = go.GetComponent<Canvas>();
        if (cam == null) c.renderMode = RenderMode.ScreenSpaceOverlay;
        else { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 40; }
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return c;
    }

    static Camera MakeCamera()
    {
        GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); go.tag = "MainCamera";
        go.transform.position = new Vector3(0, .965f, -9);
        Camera c = go.GetComponent<Camera>(); c.fieldOfView = 15.94f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Hex("#060707"); c.farClipPlane = 100;
        return c;
    }

    static void Common(out Camera cam, out Canvas back, out Canvas front)
    {
        cam = MakeCamera();
        back = MakeCanvas("BackgroundCanvas", cam);
        Img(Full("Background", back.transform), _background, Color.white);
        front = MakeCanvas("Canvas", null);
        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.30f, .33f, .37f);
        Light(new Vector3(28, 32, 0), 1.5f, new Color(1, .95f, .88f), "KeyLight");
        Light(new Vector3(25, 215, 0), 1.1f, new Color(.8f, .9f, 1), "RimLight");
    }

    static void Light(Vector3 euler, float intensity, Color c, string name)
    {
        Light l = new GameObject(name, typeof(Light)).GetComponent<Light>(); l.type = LightType.Directional; l.intensity = intensity; l.color = c; l.shadows = LightShadows.Soft; l.transform.eulerAngles = euler;
    }

    static GameObject MakeModel(string prefabPath, string name, float screenX, float yaw)
    {
        GameObject prefab = Load<GameObject>(prefabPath);
        GameObject m = Object.Instantiate(prefab.transform.Find("Model").gameObject);
        m.name = "Model";
        GameObject root = new GameObject(name);
        m.transform.SetParent(root.transform, false);
        m.transform.localPosition = Vector3.zero; m.transform.localRotation = prefab.transform.Find("Model").localRotation;
        foreach (Transform t in m.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        foreach (MonoBehaviour b in m.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
        SkinnedMeshRenderer r = m.GetComponentInChildren<SkinnedMeshRenderer>();
        m.transform.localScale *= 1.93f / r.bounds.size.y;
        m.transform.localPosition = new Vector3(0, -r.bounds.min.y, 0);
        root.transform.position = new Vector3((screenX - 960f) * 2.52f / 1080f, 0, 0);
        root.transform.eulerAngles = new Vector3(0, yaw, 0);
        PlayerAppearance a = root.AddComponent<PlayerAppearance>();
        SerializedObject from = new SerializedObject(prefab.GetComponentInChildren<PlayerAppearance>(true));
        Set(a, BodyMaterials());
        Set(a, ("_renderer", r), ("_hoodieMaterial", from.FindProperty("_hoodieMaterial").objectReferenceValue), ("_armbandMaterial", from.FindProperty("_armbandMaterial").objectReferenceValue),
            ("_hoodieColor", from.FindProperty("_hoodieColor").colorValue), ("_armbandColor", from.FindProperty("_armbandColor").colorValue));
        return root;
    }

    static void Glow(Canvas back, float screenX)
    {
        RectTransform r = Node("FloorGlow", back.transform, false, 0, 0, 560, 120);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(screenX - 960f, -435f);
        Img(r, _glow, new Color(.75f, .8f, .82f, .17f));
    }

    static void BuildCreator(CharacterOptionsData options)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Common(out Camera cam, out Canvas back, out Canvas front);
        Glow(back, 690); Glow(back, 1230);
        CharacterMenuSlot a = Slot(front.transform, options, false, MakeModel("Assets/Prefabs/Player1.prefab", "Player1Model", 690, 158));
        CharacterMenuSlot b = Slot(front.transform, options, true, MakeModel("Assets/Prefabs/Player2.prefab", "Player2Model", 1230, 202));
        RectTransform c = Node("Countdown", front.transform, false, 0, 0, 900, 50);
        c.anchorMin = c.anchorMax = c.pivot = new Vector2(.5f, 1); c.anchoredPosition = new Vector2(0, -40);
        TMP_Text count = Text(c, "To the stash in 3", _regular, 34, Bright, TextAlignmentOptions.Midline);
        CharacterMenu menu = new GameObject("CharacterMenu").AddComponent<CharacterMenu>();
        Set(menu, ("_options", options), ("_slots", new Object[] { a, b }), ("_countdownText", count), ("_camera", cam));
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/CharacterCreator.unity");
    }

    static CharacterMenuSlot Slot(Transform canvas, CharacterOptionsData options, bool right, GameObject model)
    {
        Color player = right ? Teal : Amber;
        TextAlignmentOptions al = right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
        RectTransform root = Node(right ? "Player2" : "Player1", canvas, right, 0, 0, 900, 1080);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(right ? 1 : 0, .5f); root.anchoredPosition = Vector2.zero;
        Text(Node("PlayerLabel", root, right, 110, 110, 430, 40), right ? "Player 2" : "Player 1", _medium, 30, player, al);

        RectTransform join = Node("Join", root, right, 0, 0, 900, 1080);
        Text(Node("Title", join, right, 110, 160, 600, 80), "Press Space or A to join", _medium, 64, Bright, al);

        RectTransform choose = Node("Choose", root, right, 0, 0, 900, 1080);
        Text(Node("Title", choose, right, 110, 160, 430, 80), "Characters", _medium, 64, Bright, al);
        List<Object> rows = new List<Object>();
        for (int i = 0; i < options.maxCharacters; i++) rows.Add(Row("Character" + (i + 1), choose, right, 285 + i * 64, "Character", 46, player, false));
        RectTransform del = Node("DeleteLine", choose, right, 110, 820, 430, 3);
        Image delLine = Img(del, _white, Red); delLine.type = Image.Type.Filled; delLine.fillMethod = Image.FillMethod.Horizontal; delLine.fillOrigin = right ? 1 : 0; delLine.fillAmount = 0;

        RectTransform nameP = Node("Name", root, right, 0, 0, 900, 1080);
        TMP_Text nameText = Text(Node("NameText", nameP, right, 110, 155, 430, 110), "Name", _semiBold, 104, Bright, al);
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 50; nameText.fontSizeMax = 104;
        Img(Node("Line", nameP, right, 110, 270, 430, 3), _white, player);
        TMP_Text message = Text(Node("Message", nameP, right, 110, 280, 430, 36), "", _regular, 28, Grey, al);

        RectTransform lettersR = Node("Letters", nameP, right, 110, 340, 403, 260);
        List<Object> cells = new List<Object>();
        for (int i = 0; i < 40; i++) cells.Add(Text(Node("Cell" + i, lettersR, false, i % 8 * 51, i / 8 * 52, 46, 47), "A", _regular, 35, Grey, TextAlignmentOptions.Midline));
        RectTransform under = Node("SelectedLine", ((TMP_Text)cells[0]).transform, false, 0, 44, 46, 3); Img(under, _white, player);
        LetterGrid grid = lettersR.gameObject.AddComponent<LetterGrid>();
        Set(grid, ("_cells", cells.ToArray()), ("_selectedLine", under), ("_normalColor", Grey), ("_selectedColor", Color.white));

        RectTransform look = Node("Look", root, right, 0, 0, 900, 1080);
        Object[] parts = { Row("Hoodie", look, right, 325, "Hoodie", 40, player, true), Row("Trousers", look, right, 383, "Trousers", 40, player, true), Row("Skin", look, right, 441, "Skin", 40, player, true) };
        RectTransform w = Node("ColorWheel", look, right, 110, 528, 280, 340);
        RawImage wheel = Raw(Node("Wheel", w, false, 0, 0, 280, 280));
        RectTransform marker = Center(Node("Marker", wheel.transform, false, 0, 0, 38, 38)); marker.anchorMin = marker.anchorMax = new Vector2(.5f, .5f);
        Img(marker, _disc, Color.black);
        Img(Center(Node("Ring", marker, false, 0, 0, 34, 34)), _disc, Color.white);
        Image markerColor = Img(Center(Node("Color", marker, false, 0, 0, 27, 27)), _disc, Color.white);
        RawImage bar = Raw(Node("Brightness", w, false, 0, 308, 280, 16));
        RectTransform barMarker = Node("Marker", bar.transform, false, 0, 0, 9, 32); barMarker.anchorMin = barMarker.anchorMax = new Vector2(0, .5f); barMarker.pivot = new Vector2(.5f, .5f); barMarker.anchoredPosition = Vector2.zero;
        Img(barMarker, _white, Color.black);
        Img(Center(Node("Inner", barMarker, false, 0, 0, 5, 28)), _white, Color.white);
        ColorWheel cw = w.gameObject.AddComponent<ColorWheel>();
        Set(cw, ("_options", options), ("_wheel", wheel), ("_marker", marker), ("_markerColor", markerColor), ("_bar", bar), ("_barMarker", barMarker));

        RectTransform skin = Node("SkinTones", look, right, 110, 540, 430, 70);
        List<Object> tones = new List<Object>();
        for (int i = 0; i < options.skinTones.Length; i++)
        {
            float x = (right ? options.skinTones.Length - 1 - i : i) * 64;
            RectTransform t = Node("Tone" + (i + 1), skin, right, x, 0, 50, 50);
            Image ti = Img(t, _white, options.skinTones[i], true);
            RectTransform l = Node("SelectedLine", t, false, 0, 59, 50, 3); Img(l, _white, player);
            CharacterMenuRow row = t.gameObject.AddComponent<CharacterMenuRow>();
            Set(row, ("_color", ti), ("_selectedLine", l.gameObject));
            tones.Add(row);
        }

        RectTransform ready = Node("Ready", root, right, 0, 0, 900, 1080);
        Text(Node("ReadyText", ready, right, 110, 320, 430, 60), "Ready", _medium, 46, Bright, al);
        TMP_Text hint = Text(Node("Hints", root, right, 110, 985, 840, 36), "", _regular, 25, Grey, al);

        CharacterMenuSlot slot = root.gameObject.AddComponent<CharacterMenuSlot>();
        PlayerAppearance ap = model.GetComponent<PlayerAppearance>();
        Set(slot, ("_playerColor", player), ("_defaultHoodieColor", ap.HoodieColor), ("_model", ap), ("_joinPanel", join.gameObject), ("_choosePanel", choose.gameObject), ("_characterRows", rows.ToArray()),
            ("_deleteLine", delLine), ("_namePanel", nameP.gameObject), ("_nameText", nameText), ("_messageText", message), ("_messageColor", Grey), ("_errorColor", Red), ("_letters", grid), ("_lookPanel", look.gameObject),
            ("_partRows", parts), ("_wheel", cw), ("_skinPanel", skin.gameObject), ("_skinRows", tones.ToArray()), ("_readyPanel", ready.gameObject), ("_hintText", hint));
        return slot;
    }

    static RawImage Raw(RectTransform r) { RawImage i = r.gameObject.AddComponent<RawImage>(); i.raycastTarget = true; return i; }
    static RectTransform Center(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = Vector2.zero; return r; }

    static void BuildStash()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Common(out Camera cam, out Canvas back, out Canvas front);
        StashMenu stash = new GameObject("StashMenu").AddComponent<StashMenu>();
        RectTransform box = Node("Content", front.transform, false, 0, 0, 1920, 1080); Center(box);
        Text(Node("Title", box, false, 160, 130, 900, 200), "Stash", _semiBold, 190, Bright, TextAlignmentOptions.MidlineLeft);
        TMP_Text n1 = Text(Node("Player1Name", box, false, 160, 370, 700, 80), "Player 1", _medium, 64, Amber, TextAlignmentOptions.MidlineLeft);
        TMP_Text n2 = Text(Node("Player2Name", box, false, 160, 450, 700, 80), "Player 2", _medium, 64, Teal, TextAlignmentOptions.MidlineLeft);
        Button start = MenuItem(box, "Start", 780), backB = MenuItem(box, "Back", 885);
        UnityEventTools.AddPersistentListener(start.onClick, stash.StartRun);
        UnityEventTools.AddPersistentListener(backB.onClick, stash.BackToCharacters);
        Object.FindAnyObjectByType<EventSystem>().firstSelectedGameObject = start.gameObject;
        Set(stash, ("_nameTexts", new Object[] { n1, n2 }));
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/Stash.unity");
    }

    static Button MenuItem(Transform parent, string text, float y)
    {
        RectTransform r = Node(text, parent, true, 170, y, 420, 90);
        Img(r, null, Color.clear, true);
        TMP_Text label = Text(Node("Label", r, true, 0, 0, 280, 90), text, _regular, 74, Grey, TextAlignmentOptions.MidlineRight);
        RectTransform line = Node("SelectedLine", r, true, 300, 43, 90, 4); Img(line, _white, Amber); line.gameObject.SetActive(false);
        Button b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        MenuButton mb = r.gameObject.AddComponent<MenuButton>();
        Set(mb, ("_label", label), ("_selectedLine", line.gameObject), ("_normalColor", Grey), ("_selectedColor", Bright));
        return b;
    }

    static void SetupTestingArea(CharacterOptionsData options)
    {
        var s = EditorSceneManager.OpenScene("Assets/Scenes/TestingArea.unity", OpenSceneMode.Single);
        Set(Object.FindAnyObjectByType<InputManager>(), ("_characterOptions", options));
        EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
    }

    static void SetupMainMenu()
    {
        var s = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Set(Object.FindAnyObjectByType<MainMenu>(), ("_gameScene", "CharacterCreator"));
        EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
    }

    static void SetupBuildSettings()
    {
        List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
        int at = 1;
        foreach (string p in new[] { "Assets/Scenes/CharacterCreator.unity", "Assets/Scenes/Stash.unity" })
            if (!list.Any(x => x.path == p)) list.Insert(at++, new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
