using UnityEngine;
using UnityEngine.UI;

namespace FlappyBird
{
  /// <summary>
  /// Interfejs: wynik, rekord, pasek życia (3 HP), aktywne efekty, komunikaty i panel statusu.
  /// </summary>
  public sealed class Hud : MonoBehaviour
  {
    private static readonly Color HealthFull = new(0.95f, 0.25f, 0.3f);
    private static readonly Color HealthEmpty = new(0.15f, 0.12f, 0.18f, 0.75f);

    private GameObject _content;
    private Image _healthTrack;
    private Text _score;
    private Text _best;
    private Text _status;
    private GameObject _statusPanel;
    private Text _effects;
    private Text _popup;
    private Text _multiplier;
    private Text _gain;
    private Text _info;
    private float _gainTime;
    private int _lastStreak = -1;
    private float _lastTotal = -1f;
    private Image[] _healthSegments;
    private RectTransform _healthBar;
    private RectTransform _healthFill;
    private Text _healthText;
    private int _healthMax = 3;

    private Vector3 _scoreBaseScale = Vector3.one;
    private float _scorePunch;
    private float _popupTime;
    private float _healthShake;
    private Vector2 _healthBasePos;
    private int _shownHealth = -1;

    public static Hud Create(int maxHealth)
    {
      var canvasObject = new GameObject("HUD");
      var canvas = canvasObject.AddComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      var scaler = canvasObject.AddComponent<CanvasScaler>();
      scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
      scaler.referenceResolution = new Vector2(1920f, 1080f);
      scaler.matchWidthOrHeight = 1f;
      canvasObject.AddComponent<GraphicRaycaster>();

      var hud = canvasObject.AddComponent<Hud>();
      var content = new GameObject("Content", typeof(RectTransform));
      content.transform.SetParent(canvasObject.transform, false);
      var contentRect = (RectTransform)content.transform;
      contentRect.anchorMin = Vector2.zero;
      contentRect.anchorMax = Vector2.one;
      contentRect.offsetMin = Vector2.zero;
      contentRect.offsetMax = Vector2.zero;
      hud._content = content;
      var root = content.transform;

      hud._score = CreateText(root, "Score", 110, TextAnchor.UpperCenter);
      Place(hud._score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(600f, 160f));
      hud._scoreBaseScale = hud._score.transform.localScale;

      // Pasek życia: etykieta + segmenty.
      var bar = new GameObject("HealthBar", typeof(RectTransform)).GetComponent<RectTransform>();
      bar.SetParent(root, false);
      Place(bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(420f, 70f));
      hud._healthBar = bar;
      hud._healthBasePos = bar.anchoredPosition;

      var frame = bar.gameObject.AddComponent<Image>();
      frame.color = new Color(0.05f, 0.08f, 0.15f, 0.55f);
      frame.raycastTarget = false;

      var label = CreateText(bar, "Label", 40, TextAnchor.MiddleLeft);
      Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(90f, 60f));
      label.text = "HP";

      hud._healthMax = maxHealth;
      {
        // Tryb liczbowy (np. 100 HP do testów): pasek wypełnienia + licznik zamiast segmentów.
        var track = new GameObject("Track", typeof(RectTransform)).AddComponent<Image>();
        track.rectTransform.SetParent(bar, false);
        track.raycastTarget = false;
        track.color = HealthEmpty;
        hud._healthTrack = track;
        Place(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, 0f), new Vector2(300f, 42f));

        var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
        fill.rectTransform.SetParent(track.rectTransform, false);
        fill.raycastTarget = false;
        fill.color = HealthFull;
        hud._healthFill = fill.rectTransform;
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;

        hud._healthText = CreateText(track.rectTransform, "HealthText", 30, TextAnchor.MiddleCenter);
        hud._healthText.rectTransform.anchorMin = Vector2.zero;
        hud._healthText.rectTransform.anchorMax = Vector2.one;
        hud._healthText.rectTransform.offsetMin = Vector2.zero;
        hud._healthText.rectTransform.offsetMax = Vector2.zero;
      }

      hud._healthSegments = new Image[3];
      for (var i = 0; i < hud._healthSegments.Length; i++)
      {
        var seg = new GameObject($"Segment_{i}", typeof(RectTransform)).AddComponent<Image>();
        seg.rectTransform.SetParent(bar, false);
        seg.raycastTarget = false;
        Place(seg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f + (i * 102f), 0f), new Vector2(92f, 42f));
        seg.color = HealthFull;
        hud._healthSegments[i] = seg;
      }

      hud.SetMaxHealth(maxHealth);

      hud._multiplier = CreateText(root, "Multiplier", 38, TextAnchor.UpperCenter);
      Place(hud._multiplier.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(560f, 50f));
      hud._multiplier.fontSize = 32;
      hud._multiplier.text = string.Empty;

      hud._gain = CreateText(root, "Gain", 64, TextAnchor.MiddleLeft);
      Place(hud._gain.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(170f, -95f), new Vector2(300f, 90f));
      hud._gain.text = string.Empty;

      hud._best = CreateText(root, "Best", 34, TextAnchor.UpperLeft);
      Place(hud._best.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -122f), new Vector2(600f, 50f));

      hud._info = CreateText(root, "Info", 26, TextAnchor.UpperLeft);
      Place(hud._info.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -172f), new Vector2(520f, 110f));

      hud._effects = CreateText(root, "Effects", 34, TextAnchor.UpperRight);
      Place(hud._effects.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(560f, 300f));
      hud._effects.fontSize = 30;

      hud._popup = CreateText(root, "Popup", 58, TextAnchor.MiddleCenter);
      Place(hud._popup.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1200f, 90f));
      hud._popup.fontSize = 50;
      hud._popup.text = string.Empty;

      var panel = new GameObject("StatusPanel", typeof(RectTransform)).AddComponent<Image>();
      panel.rectTransform.SetParent(root, false);
      panel.color = new Color(0.05f, 0.1f, 0.2f, 0.45f);
      panel.raycastTarget = false;
      Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(900f, 200f));
      hud._statusPanel = panel.gameObject;

      hud._status = CreateText(panel.rectTransform, "Status", 52, TextAnchor.MiddleCenter);
      hud._status.rectTransform.anchorMin = Vector2.zero;
      hud._status.rectTransform.anchorMax = Vector2.one;
      hud._status.rectTransform.offsetMin = Vector2.zero;
      hud._status.rectTransform.offsetMax = Vector2.zero;
      return hud;
    }

    public void SetScore(int score, bool punch)
    {
      _score.text = score.ToString();
      if (punch)
      {
        _scorePunch = 1f;
      }
    }

    public void SetBest(int best) => _best.text = $"Rekord: {best}";

    public void SetStatus(string text)
    {
      _status.text = text;
      _statusPanel.SetActive(!string.IsNullOrEmpty(text));
    }

    public void SetEffects(string text) => _effects.text = text;

    public void SetInfo(string text) => _info.text = text;
    /// <summary>Pasek serii i mnożnika punktów pod wynikiem (ukryty, gdy mnożnik = ×1 i brak serii).</summary>
    public void SetMultiplier(float total, int streak)
    {
      if (streak == _lastStreak && Mathf.Approximately(total, _lastTotal))
      {
        return;
      }

      _lastStreak = streak;
      _lastTotal = total;
      if (streak <= 0 && total <= 1.001f)
      {
        _multiplier.text = string.Empty;
        return;
      }

      var hot = Mathf.Clamp01((total - 1f) / 3f);
      _multiplier.color = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.2f), hot);
      _multiplier.text = $"SERIA {streak}   •   mnożnik ×{total:0.#}";
    }

    /// <summary>Wyskakujący przyrost punktów obok wyniku (np. "+6").</summary>
    public void ShowGain(string text, Color color)
    {
      _gain.text = text;
      _gain.color = color;
      _gainTime = 1f;
    }

    /// <summary>Pokazuje albo ukrywa cały interfejs gry (np. w menu głównym).</summary>
    public void SetVisible(bool visible) => _content.SetActive(visible);

    /// <summary>Do 6 HP: segmenty; powyżej: pasek liczbowy (np. 100 HP w trybie testowym).</summary>
    public void SetMaxHealth(int max)
    {
      _healthMax = max;
      var numeric = max > 6;
      _healthTrack.gameObject.SetActive(numeric);
      for (var i = 0; i < _healthSegments.Length; i++)
      {
        _healthSegments[i].gameObject.SetActive(!numeric);
      }

      _shownHealth = -1;
      SetHealth(max);
    }

    public void SetHealth(int health)
    {
      if (_shownHealth >= 0 && health < _shownHealth)
      {
        _healthShake = 1f;
      }

      _shownHealth = health;
      if (_healthMax > 6)
      {
        _healthFill.anchorMax = new Vector2(Mathf.Clamp01(health / (float)_healthMax), 1f);
        _healthText.text = $"{health} / {_healthMax}";
      }

      for (var i = 0; i < _healthSegments.Length; i++)
      {
        _healthSegments[i].color = i < health ? HealthFull : HealthEmpty;
      }
    }

    public void ShowPopup(string text, Color color)
    {
      _popup.text = text;
      _popup.color = color;
      _popupTime = 1.6f;
    }

    private void Update()
    {
      var dt = Time.unscaledDeltaTime;

      _scorePunch = Mathf.MoveTowards(_scorePunch, 0f, dt * 4f);
      _score.transform.localScale = _scoreBaseScale * (1f + (_scorePunch * _scorePunch * 0.35f));

      _gainTime = Mathf.Max(0f, _gainTime - dt);
      var gc = _gain.color;
      gc.a = Mathf.Clamp01(_gainTime / 0.35f);
      _gain.color = gc;
      var rise = 1f - _gainTime;
      _gain.rectTransform.anchoredPosition = new Vector2(170f, -95f + (rise * 40f));
      _gain.transform.localScale = Vector3.one * (1f + (Mathf.Clamp01((_gainTime - 0.8f) / 0.2f) * 0.5f));

      _popupTime = Mathf.Max(0f, _popupTime - dt);
      var c = _popup.color;
      c.a = Mathf.Clamp01(_popupTime / 0.4f);
      _popup.color = c;
      _popup.transform.localScale = Vector3.one * (1f + (Mathf.Clamp01((_popupTime - 1.4f) / 0.2f) * 0.3f));

      // Drżenie paska życia po utracie HP + pulsowanie ostatniego segmentu.
      _healthShake = Mathf.MoveTowards(_healthShake, 0f, dt * 2.5f);
      _healthBar.anchoredPosition = _healthBasePos + (new Vector2(Mathf.Sin(Time.time * 60f), 0f) * (12f * _healthShake));
      if (_shownHealth == 1 && _healthMax <= 6)
      {
        var pulse = 0.65f + (Mathf.Sin(Time.time * 8f) * 0.35f);
        _healthSegments[0].color = Color.Lerp(HealthEmpty, HealthFull, pulse);
      }
    }

    internal static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
      rect.anchorMin = anchor;
      rect.anchorMax = anchor;
      rect.pivot = pivot;
      rect.anchoredPosition = position;
      rect.sizeDelta = size;
    }

    internal static Text CreateText(Transform parent, string name, int fontSize, TextAnchor alignment)
    {
      var textObject = new GameObject(name, typeof(RectTransform));
      textObject.transform.SetParent(parent, false);
      var text = textObject.AddComponent<Text>();
      text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
      text.fontSize = fontSize;
      text.fontStyle = FontStyle.Bold;
      text.alignment = alignment;
      text.color = Color.white;
      text.raycastTarget = false;
      text.supportRichText = true;
      text.horizontalOverflow = HorizontalWrapMode.Overflow;
      text.verticalOverflow = VerticalWrapMode.Overflow;
      var outline = textObject.AddComponent<Outline>();
      outline.effectColor = new Color(0.05f, 0.1f, 0.2f, 0.9f);
      outline.effectDistance = new Vector2(3f, -3f);
      var shadow = textObject.AddComponent<Shadow>();
      shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
      shadow.effectDistance = new Vector2(0f, -6f);
      return text;
    }
  }
}
