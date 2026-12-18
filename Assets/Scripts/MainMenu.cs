using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FlappyBird
{
  /// <summary>
  /// Menu główne, pauza i opcje. Własna obsługa myszy i klawiatury (bez EventSystem):
  /// strzałki / W,S — wybór, Enter — zatwierdzenie, Esc — wstecz / wznów.
  /// Działa na czasie nieskalowanym, więc działa też podczas pauzy.
  /// </summary>
  public sealed class MainMenu : MonoBehaviour
  {
    public enum Page
    {
      Main,
      Pause,
      Options,
    }

    private sealed class Entry
    {
      public Func<string> Label;
      public Action Click;
    }

    private sealed class ButtonView
    {
      public RectTransform Rect;
      public Image Background;
      public Text Text;
    }

    private static readonly Color PanelColor = new(0.04f, 0.09f, 0.18f, 0.78f);
    private static readonly Color ButtonColor = new(0.14f, 0.3f, 0.5f, 0.95f);
    private static readonly Color ButtonSelected = new(0.95f, 0.62f, 0.14f, 1f);

    private const int MaxButtons = 6;
    private const float ButtonHeight = 86f;
    private const float ButtonGap = 18f;

    private GameManager _manager;
    private GameObject _root;
    private RectTransform _panel;
    private Text _title;
    private Text _subtitle;
    private Text _hint;
    private readonly List<ButtonView> _buttons = new();
    private readonly List<Entry> _entries = new();
    private Page _page;
    private int _selected;
    private int _openedFrame = -1;
    private Vector2 _lastMouse;

    public bool IsOpen => _root != null && _root.activeSelf;

    public static MainMenu Create(GameManager manager)
    {
      var canvasObject = new GameObject("Menu");
      var canvas = canvasObject.AddComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      canvas.sortingOrder = 50;
      var scaler = canvasObject.AddComponent<CanvasScaler>();
      scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
      scaler.referenceResolution = new Vector2(1920f, 1080f);
      scaler.matchWidthOrHeight = 1f;

      var menu = canvasObject.AddComponent<MainMenu>();
      menu._manager = manager;
      menu.Build(canvasObject.transform);
      menu._root.SetActive(false);
      return menu;
    }

    private void Build(Transform parent)
    {
      _root = new GameObject("Root", typeof(RectTransform));
      _root.transform.SetParent(parent, false);
      var rootRect = (RectTransform)_root.transform;
      rootRect.anchorMin = Vector2.zero;
      rootRect.anchorMax = Vector2.one;
      rootRect.offsetMin = Vector2.zero;
      rootRect.offsetMax = Vector2.zero;

      var dim = _root.AddComponent<Image>();
      dim.color = new Color(0.02f, 0.05f, 0.12f, 0.38f);
      dim.raycastTarget = false;

      _title = Hud.CreateText(_root.transform, "Title", 118, TextAnchor.MiddleCenter);
      Hud.Place(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1600f, 150f));

      _subtitle = Hud.CreateText(_root.transform, "Subtitle", 38, TextAnchor.MiddleCenter);
      Hud.Place(_subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 232f), new Vector2(1400f, 60f));

      var panel = new GameObject("Panel", typeof(RectTransform)).AddComponent<Image>();
      panel.transform.SetParent(_root.transform, false);
      panel.color = PanelColor;
      panel.raycastTarget = false;
      _panel = panel.rectTransform;

      for (var i = 0; i < MaxButtons; i++)
      {
        var background = new GameObject($"Button_{i}", typeof(RectTransform)).AddComponent<Image>();
        background.transform.SetParent(_panel, false);
        background.raycastTarget = false;
        var text = Hud.CreateText(background.transform, "Label", 44, TextAnchor.MiddleCenter);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
        _buttons.Add(new ButtonView { Rect = background.rectTransform, Background = background, Text = text });
      }

      _hint = Hud.CreateText(_root.transform, "Hint", 30, TextAnchor.MiddleCenter);
      Hud.Place(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(1600f, 50f));
      _hint.color = new Color(1f, 1f, 1f, 0.8f);
    }

    public void Show(Page page)
    {
      _page = page;
      _selected = 0;
      _openedFrame = Time.frameCount;
      _root.SetActive(true);
      Rebuild();
    }

    public void Hide()
    {
      _root.SetActive(false);
    }

    private void Rebuild()
    {
      _entries.Clear();
      switch (_page)
      {
        case Page.Main:
          _title.text = "FLAPPY BIRD <color=#FFC94A>ARENA</color>";
          _subtitle.text = $"Rekord: {_manager.BestScore}";
          _entries.Add(new Entry { Label = () => "GRAJ", Click = () => _manager.StartFromMenu() });
          _entries.Add(new Entry { Label = () => "OPCJE", Click = () => Show(Page.Options) });
          _entries.Add(new Entry { Label = () => "WYJŚCIE", Click = Quit });
          _hint.text = "↑ ↓ / mysz — wybór     Enter / klik — zatwierdź     w grze: Spacja / klik — skok, Esc — pauza";
          break;

        case Page.Pause:
          _title.text = "PAUZA";
          _subtitle.text = $"Wynik: {_manager.Score}";
          _entries.Add(new Entry { Label = () => "WZNÓW", Click = () => _manager.Resume() });
          _entries.Add(new Entry { Label = () => "MENU GŁÓWNE", Click = () => _manager.QuitToMenu() });
          _hint.text = "Esc — wznów";
          break;

        default:
          _title.text = "OPCJE";
          _subtitle.text = "Zmiany działają od następnej gry";
          _entries.Add(new Entry
          {
            Label = () => $"Sterowanie:  {ControlModeInfo.Name(GameSettings.Control)}",
            Click = () => GameSettings.Control = ControlModeInfo.Next(GameSettings.Control),
          });
          _entries.Add(new Entry
          {
            Label = () => $"100 HP (testy):  {(GameSettings.Test100Hp ? "WŁ." : "WYŁ.")}",
            Click = () => GameSettings.Test100Hp = !GameSettings.Test100Hp,
          });
          _entries.Add(new Entry
          {
            Label = () => $"Pitstopy co {GameManager.PitstopInterval} słupków:  {(GameSettings.Pitstops ? "WŁ." : "WYŁ.")}",
            Click = () => GameSettings.Pitstops = !GameSettings.Pitstops,
          });
          _entries.Add(new Entry
          {
            Label = () => $"Pora roku na starcie:  {SeasonInfo.Name(GameSettings.StartSeason)}",
            Click = () => GameSettings.StartSeason = SeasonInfo.Next(GameSettings.StartSeason),
          });
          _entries.Add(new Entry { Label = () => "WRÓĆ", Click = () => Show(Page.Main) });
          _hint.text = "Enter / klik — przełącz     Esc — wróć";
          break;
      }

      var count = _entries.Count;
      var height = (count * ButtonHeight) + ((count - 1) * ButtonGap) + 70f;
      Hud.Place(_panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 175f), new Vector2(900f, height));
      for (var i = 0; i < _buttons.Count; i++)
      {
        var button = _buttons[i];
        button.Rect.gameObject.SetActive(i < count);
        if (i < count)
        {
          Hud.Place(button.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -35f - (i * (ButtonHeight + ButtonGap))), new Vector2(780f, ButtonHeight));
        }
      }

      Refresh();
    }

    private void Refresh()
    {
      for (var i = 0; i < _entries.Count; i++)
      {
        var button = _buttons[i];
        var selected = i == _selected;
        button.Text.text = _entries[i].Label();
        button.Background.color = selected ? ButtonSelected : ButtonColor;
        button.Rect.localScale = Vector3.one * (selected ? 1.04f : 1f);
      }
    }

    private void Update()
    {
      if (!IsOpen)
      {
        return;
      }

      var keyboard = Keyboard.current;
      var mouse = Mouse.current;
      var count = _entries.Count;

      if (mouse != null)
      {
        var position = mouse.position.ReadValue();
        if ((position - _lastMouse).sqrMagnitude > 1f)
        {
          _lastMouse = position;
          for (var i = 0; i < count; i++)
          {
            if (RectTransformUtility.RectangleContainsScreenPoint(_buttons[i].Rect, position, null) && _selected != i)
            {
              _selected = i;
              Refresh();
            }
          }
        }
      }

      if (keyboard != null)
      {
        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
        {
          _selected = (_selected + 1) % count;
          Refresh();
        }
        else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
        {
          _selected = (_selected + count - 1) % count;
          Refresh();
        }

        if (keyboard.escapeKey.wasPressedThisFrame && _openedFrame != Time.frameCount)
        {
          Back();
          return;
        }

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
          Activate(_selected);
          return;
        }
      }

      if (mouse != null && mouse.leftButton.wasPressedThisFrame)
      {
        var position = mouse.position.ReadValue();
        for (var i = 0; i < count; i++)
        {
          if (RectTransformUtility.RectangleContainsScreenPoint(_buttons[i].Rect, position, null))
          {
            Activate(i);
            return;
          }
        }
      }
    }

    private void Activate(int index)
    {
      if (index < 0 || index >= _entries.Count)
      {
        return;
      }

      _manager.NoteMenuInput();
      var wasPage = _page;
      _entries[index].Click();
      if (IsOpen && _page == wasPage)
      {
        if (wasPage == Page.Options)
        {
          GameSettings.Save();
        }

        Refresh();
      }
    }

    private void Back()
    {
      _manager.NoteMenuInput();
      switch (_page)
      {
        case Page.Options:
          GameSettings.Save();
          Show(Page.Main);
          break;
        case Page.Pause:
          _manager.Resume();
          break;
      }
    }

    private static void Quit()
    {
#if UNITY_EDITOR
      UnityEditor.EditorApplication.isPlaying = false;
#else
      Application.Quit();
#endif
    }
  }
}
