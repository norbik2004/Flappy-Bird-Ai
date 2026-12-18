using System;
using UnityEngine;

namespace FlappyBird
{
  public enum GameState
  {
    /// <summary>Menu główne (ptak w gnieździe, gra nie ruszyła).</summary>
    Menu,
    Ready,
    Playing,
    GameOver,
    /// <summary>Po śmierci: ptak wraca do gniazda; start możliwy dopiero po dotarciu.</summary>
    Returning,
    /// <summary>Pitstop co 100 punktów: lot do gniazda odpoczynku, leczenie i zmiana pory roku.</summary>
    Pitstop,
  }

  /// <summary>
  /// Steruje epizodem: start, punkty (typ słupa × efekty × seria), życie (3 HP), znajdźki,
  /// koniec, powrót do gniazda i reset.
  /// Dotknięcie rury, podłoża lub sufitu odbiera 1 HP i daje krótką nietykalność;
  /// epizod kończy się po utracie wszystkich HP.
  /// </summary>
  public sealed class GameManager : MonoBehaviour
  {
    public const int NormalMaxHealth = 3;
    public const int TestMaxHealth = 100;

    /// <summary>Zdrowie ptaka: 3 HP albo 100 HP, gdy włączono tryb testowy w opcjach.</summary>
    public static int MaxHealth => GameSettings.Test100Hp ? TestMaxHealth : NormalMaxHealth;

    /// <summary>Co ile miniętych słupków ptak ma pitstop (odpoczynek w gnieździe, nowa pora roku).</summary>
    public const int PitstopInterval = 50;

    /// <summary>Co ile słupków na trawie pojawia się grupka widzów robiących ptakowi zdjęcia.</summary>
    public const int PhotoEvery = 15;
    private const float RestDuration = 5.5f;
    private const float SkipAfter = 5f; // nie da się ruszyć wcześniej niż po 5 s odpoczynku
    private const string BestScoreKey = "FlappyBirdArena.BestScore";

    [SerializeField] private BirdController bird;
    [SerializeField] private PipeSpawner spawner;
    [SerializeField] private float restartDelay = 0.6f;
    [SerializeField] private float invulnerabilityTime = 1.6f;

    private Hud _hud;
    private MainMenu _menu;
    private int _menuInputFrame = -1;
    private Nest _nest;
    private int _score;
    private int _bestScore;
    private float _gameOverTime;
    private float _invulnerableUntil;
    private int _streak;
    private float _returnTime;
    private float _returnY;
    private float _returnVy;
    private int _nextPitstop = PitstopInterval;
    private int _pipesPassed;
    private bool _pitstopPending;
    private bool _pitstopResting;
    private float _restTimer;
    private float _healTimer;
    private int _shownCountdown = -1;
    private string _lastInfo = string.Empty;

    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Menu;
    public bool IsPaused { get; private set; }
    public bool IsPlaying => State == GameState.Playing;

    /// <summary>Czy tło / podłoże ma się przewijać (tylko w trakcie lotu — na starcie ptak siedzi w gnieździe).</summary>
    public bool IsWorldMoving => State == GameState.Playing || State == GameState.Returning || (State == GameState.Pitstop && !_pitstopResting);

    /// <summary>Gniazdo wjeżdża z prawej strony (powrót po śmierci albo dolot do pitstopu).</summary>
    public bool IsArriving => State == GameState.Returning || (State == GameState.Pitstop && !_pitstopResting);

    /// <summary>Ptak siedzi w gnieździe (ekran startowy albo odpoczynek w pitstopie).</summary>
    public bool IsPerched => State == GameState.Menu || State == GameState.Ready || (State == GameState.Pitstop && _pitstopResting);

    public int NextPitstopPipes => _nextPitstop;
    public int PipesPassed => _pipesPassed;

    /// <summary>Pitstopy można wyłączyć (np. na czas treningu agenta RL, który ich nie obsługuje).</summary>
    public bool PitstopsEnabled { get; set; } = true;

    public bool IsInvulnerable => IsPlaying && Time.time < _invulnerableUntil;
    public int Health { get; private set; } = NormalMaxHealth;
    public int Score => _score;

    /// <summary>Liczba kolejnych słupów przebytych bez utraty HP.</summary>
    public int Streak => _streak;

    /// <summary>Mnożnik serii: +0,5 co 4 słupy, maksymalnie ×3.</summary>
    public float ComboMultiplier => 1f + (0.5f * Mathf.Min(4, _streak / 4));

    /// <summary>Łączny mnożnik punktów (seria × aktywne efekty znajdziek).</summary>
    public float ScoreMultiplier => ComboMultiplier * SeasonMultiplier * (spawner != null ? spawner.Effects.ScoreMultiplier : 1f);

    private static Season CurrentSeason => SeasonController.Instance != null ? SeasonController.Instance.Current : Season.Summer;
    private static float SeasonMultiplier => SeasonEffects.ScoreMultiplier(CurrentSeason);
    public int BestScore => _bestScore;
    public BirdController Bird => bird;
    public PipeSpawner Spawner => spawner;

    public event Action EpisodeStarted;
    public event Action EpisodeEnded;
    public event Action<int> ScoreChanged;
    public event Action<HazardKind, int> BirdDamaged;
    public event Action<PickupKind> PickupCollected;

    private void Awake()
    {
      Instance = this;
      _bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    private void OnDestroy()
    {
      if (Instance == this)
      {
        Instance = null;
      }
    }

    private void Start()
    {
      ShowMenu();
    }

    /// <summary>Menu zgłasza obsłużone wejście, żeby ta sama akcja (klik, Esc) nie zadziałała jeszcze w grze.</summary>
    public void NoteMenuInput() => _menuInputFrame = Time.frameCount;

    public void SetMenu(MainMenu menu) => _menu = menu;

    private void ShowMenu()
    {
      NoteMenuInput();
      IsPaused = false;
      Time.timeScale = 1f;
      ShowReadyState();
      State = GameState.Menu;
      _hud?.SetStatus(string.Empty);
      _hud?.SetVisible(false);
      _menu?.Show(MainMenu.Page.Main);
    }

    /// <summary>"Graj" z menu: stosuje opcje i pokazuje ekran startowy (ptak w gnieździe).</summary>
    public void StartFromMenu()
    {
      NoteMenuInput();
      PitstopsEnabled = GameSettings.Pitstops;
      SetControl(GameSettings.Control);
      SeasonController.Instance?.SetSeason(GameSettings.StartSeason, true);
      _menu?.Hide();
      _hud?.SetMaxHealth(MaxHealth);
      _hud?.SetVisible(true);
      ShowReadyState();
    }

    public void Resume()
    {
      NoteMenuInput();
      IsPaused = false;
      Time.timeScale = 1f;
      _menu?.Hide();
    }

    public void QuitToMenu() => ShowMenu();

    private GameState _lastStateSeen;
    private BotPilot _bot;
    private float _stateTime;

    public ControlMode Control { get; private set; } = ControlMode.Player;

    /// <summary>Wybór pilota: gracz (mysz/klawiatura) albo bot (heurystyczny / losowy).</summary>
    public void SetControl(ControlMode mode)
    {
      Control = mode;
      _bot = mode == ControlMode.Player ? null : new BotPilot(mode);
      if (bird != null)
      {
        bird.ReadPlayerInput = mode == ControlMode.Player;
      }
    }

    private void TickBot(float dt)
    {
      if (_bot == null || bird == null)
      {
        return;
      }

      if (State == GameState.Playing && bird.IsAlive)
      {
        if (_bot.Decide(this, dt))
        {
          bird.Flap();
        }
      }
    }

    // ---- zimowy wiatr: co kilka sekund zapowiedź ("Wiatr w górę/w dół"), potem porywisty podmuch ----
    /// <summary>Kierunek (−1 dół, +1 góra) i siła (0..1) wiatru — dla efektu wizualnego.</summary>
    public float WindDirection => _windDirection;
    public float WindIntensity { get; private set; }
    private PhotoCrowd _crowd;
    public void SetCrowd(PhotoCrowd crowd) => _crowd = crowd;

    private float _windTimer = 4f;
    private float _windDirection;
    private float _windElapsed;

    private void UpdateWind(float dt)
    {
      if (bird == null)
      {
        return;
      }

      if (!IsPlaying || !SeasonEffects.Windy(CurrentSeason))
      {
        bird.WindAcceleration = 0f;
        _windDirection = 0f;
        WindIntensity = 0f;
        _windTimer = 4f;
        return;
      }

      const float warning = 0.9f;
      const float blow = 1.6f;
      const float strength = 11f;
      if (_windDirection == 0f)
      {
        _windTimer -= dt;
        if (_windTimer <= 0f)
        {
          _windDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
          _windElapsed = 0f;
          _hud?.ShowPopup(_windDirection > 0f ? "WIATR — podmuch w górę!" : "WIATR — podmuch w dół!", new Color(0.7f, 0.9f, 1f));
        }

        bird.WindAcceleration = 0f;
        WindIntensity = 0f;
        return;
      }

      _windElapsed += dt;
      if (_windElapsed < warning)
      {
        bird.WindAcceleration = 0f;
        WindIntensity = 0.35f * (_windElapsed / warning); // zapowiedź: pierwsze smugi
      }
      else
      {
        var t = (_windElapsed - warning) / blow;
        var gust = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
        bird.WindAcceleration = _windDirection * strength * gust;
        WindIntensity = 0.35f + (0.65f * gust);
        if (t >= 1f)
        {
          bird.WindAcceleration = 0f;
          _windDirection = 0f;
          WindIntensity = 0f;
          _windTimer = UnityEngine.Random.Range(3.5f, 7f);
        }
      }
    }

    private void Pause()
    {
      IsPaused = true;
      Time.timeScale = 0f;
      _menu?.Show(MainMenu.Page.Pause);
    }

    private void OnApplicationQuit() => Time.timeScale = 1f;

    public void Bind(BirdController birdController, PipeSpawner pipeSpawner, Hud hud, Nest nest)
    {
      _nest = nest;
      bird = birdController;
      spawner = pipeSpawner;
      _hud = hud;
    }

    private void Update()
    {
      if (IsPaused || State == GameState.Menu)
      {
        return;
      }

      UpdateWind(Time.deltaTime);
      TickBot(Time.deltaTime);
      _stateTime = State == _lastStateSeen ? _stateTime + Time.deltaTime : 0f;
      _lastStateSeen = State;

      var keyboard = UnityEngine.InputSystem.Keyboard.current;
      if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && _menuInputFrame != Time.frameCount)
      {
        if (State == GameState.Ready || State == GameState.GameOver)
        {
          ShowMenu();
        }
        else
        {
          Pause();
        }

        return;
      }

      switch (State)
      {
        case GameState.Ready:
          if ((_menuInputFrame != Time.frameCount && FlapInput.WasPressedThisFrame()) || (_bot != null && _stateTime > 1.2f))
          {
            StartEpisode();
          }

          break;

        case GameState.GameOver:
          if (Time.time - _gameOverTime >= restartDelay && ((_menuInputFrame != Time.frameCount && FlapInput.WasPressedThisFrame()) || (_bot != null && _stateTime > 1.8f)))
          {
            BeginReturn();
          }

          break;

        case GameState.Returning:
          UpdateReturn(Time.deltaTime);
          break;

        case GameState.Pitstop:
          UpdatePitstop(Time.deltaTime);
          break;

        case GameState.Playing:
          // Zabezpieczenie: wylot daleko poza obszar gry kończy epizod.
          if (bird != null)
          {
            var y = bird.transform.position.y;
            if (y > GameWorld.CeilingBottomY + 1.5f || y < GameWorld.GroundTopY - 1.5f)
            {
              Health = 0;
              _hud?.SetHealth(Health);
              EndEpisode();
            }
          }

          if (_pitstopPending && spawner != null && !spawner.AnyPipeOrPickupAhead(bird.transform.position.x))
          {
            BeginPitstop();
          }

          break;
      }

      if (_hud != null && spawner != null)
      {
        _hud.SetEffects(IsPlaying ? spawner.Effects.Describe() : string.Empty);
        _hud.SetMultiplier(IsPlaying ? ScoreMultiplier : 1f, IsPlaying ? _streak : 0);
        UpdateInfoLabel();
      }
    }

    /// <summary>
    /// Punkty za słup = punkty bazowe typu × mnożnik efektów × mnożnik serii (min. 1).
    /// Trudniejsze słupy i ryzykowne znajdźki dają więcej, a seria bez trafień premiuje czystą grę.
    /// </summary>
    public void RegisterPipePassed(PipePair pair)
    {
      if (!IsPlaying)
      {
        return;
      }

      var type = pair != null ? pair.Type : PipeType.Classic;
      var effects = spawner != null ? spawner.Effects.ScoreMultiplier : 1f;
      var combo = ComboMultiplier * SeasonMultiplier;
      var points = Mathf.Max(1, Mathf.RoundToInt(PipeInfo.BasePoints(type) * effects * combo));

      _streak += 1;
      _pipesPassed += 1;
      if (_pipesPassed % PhotoEvery == 0)
      {
        _crowd?.SpawnGroup();
      }

      AddScore(points);
      CheckPitstop();
      _hud?.ShowGain($"+{points}", type == PipeType.Classic && effects * combo <= 1f ? Color.white : Color.Lerp(Color.white, new Color(1f, 0.85f, 0.25f), Mathf.Clamp01((effects * combo) - 0.5f)));
    }

    private void AddScore(int points)
    {
      _score += points;
      _hud?.SetScore(_score, true);
      ScoreChanged?.Invoke(_score);
    }

    /// <summary>
    /// Co 50 minięty słupków zapowiadamy pitstop: nowe rury przestają się pojawiać, a po minięciu
    /// ostatniej ptak leci do gniazda odpoczynku.
    /// </summary>
    private void CheckPitstop()
    {
      if (PitstopsEnabled && !_pitstopPending && _pipesPassed >= _nextPitstop && State == GameState.Playing)
      {
        _pitstopPending = true;
        if (spawner != null)
        {
          spawner.HoldSpawning = true;
        }

        _hud?.ShowPopup("PITSTOP zbliża się! Odpoczynek w gnieździe", new Color(0.6f, 1f, 0.7f));
      }
    }

    /// <summary>Ptak dotknął przeszkody: −1 HP (chyba że jest chwilowo nietykalny).</summary>
    public void NotifyHazard(HazardKind kind)
    {
      if (!IsPlaying || IsInvulnerable || bird == null)
      {
        return;
      }

      var effects = spawner != null ? spawner.Effects : null;

      // "Widmo": przelot przez rury bez obrażeń (podłoże i sufit nadal ranią).
      if (kind == HazardKind.Pipe && effects != null && effects.Ghost)
      {
        return;
      }

      // "Tarcza": blokuje jedno uderzenie (seria zostaje), potem znika.
      if (effects != null && effects.Shield)
      {
        effects.Consume(PickupKind.Shield);
        _invulnerableUntil = Time.time + 0.9f;
        bird.Bounce(kind);
        FxBurst.Spawn(bird.transform.position, 14, new Color(0.3f, 0.85f, 1f), PrimitiveType.Sphere, 0.14f, 4.5f, 0.6f, 0f, Vector3.zero);
        _hud?.ShowPopup("Tarcza zablokowała uderzenie!", PickupInfo.Color(PickupKind.Shield));
        return;
      }

      Health = Mathf.Max(0, Health - 1);
      _streak = 0;
      _hud?.SetHealth(Health);
      BirdDamaged?.Invoke(kind, Health);

      if (Health <= 0)
      {
        EndEpisode();
        return;
      }

      _invulnerableUntil = Time.time + invulnerabilityTime;
      bird.TakeHit(kind);
    }

    public void CollectPickup(Pickup pickup)
    {
      if (!IsPlaying || pickup == null || pickup.IsCollected)
      {
        return;
      }

      var kind = pickup.Kind;
      pickup.Collect();

      var bonus = PickupInfo.BonusPoints(kind) * SeasonEffects.BonusMultiplier(CurrentSeason);
      if (bonus > 0)
      {
        AddScore(bonus);
        _hud?.ShowGain($"+{bonus}", PickupInfo.Color(kind));
      }

      if (kind == PickupKind.Heart)
      {
        Health = Mathf.Min(MaxHealth, Health + 1);
        _hud?.SetHealth(Health);
      }
      else
      {
        spawner?.ApplyPickup(kind);
      }

      var duration = PickupInfo.Duration(kind);
      var scoreMult = PickupInfo.ScoreMultiplier(kind);
      var title = PickupInfo.Name(kind);
      if (bonus > 0)
      {
        title += $"  +{bonus} pkt";
      }
      else if (duration > 0f)
      {
        title += scoreMult > 1f ? $"  (punkty ×{scoreMult:0.#}, {duration:0} s)" : $"  ({duration:0} s)";
      }

      _hud?.ShowPopup(title + "!", PickupInfo.Color(kind));
      PickupCollected?.Invoke(kind);
    }

    /// <summary>Reset środowiska i natychmiastowy start epizodu (np. dla agenta RL).</summary>
    public void StartEpisode()
    {
      State = GameState.Playing;
      _crowd?.Clear();
      _score = 0;
      _streak = 0;
      _pipesPassed = 0;
      Health = MaxHealth;
      _invulnerableUntil = 0f;
      _nextPitstop = PitstopInterval;
      _pitstopPending = false;
      _pitstopResting = false;

      spawner?.ResetSpawner();
      _nest?.ResetNest();
      if (bird != null)
      {
        bird.ResetBird(new Vector3(GameWorld.BirdX, GameWorld.BirdStartY, 0f));
        bird.SetControllable(true);
        bird.Flap();
      }

      RefreshHud();
      _hud?.SetStatus(string.Empty);
      EpisodeStarted?.Invoke();
    }

    private void EndEpisode()
    {
      State = GameState.GameOver;
      _gameOverTime = Time.time;
      spawner?.SetPipesSolid(true);
      bird?.Die();

      var newBest = _score > _bestScore;
      if (newBest)
      {
        _bestScore = _score;
        PlayerPrefs.SetInt(BestScoreKey, _bestScore);
        PlayerPrefs.Save();
      }

      RefreshHud();
      _hud?.SetStatus(newBest
        ? $"NOWY REKORD: {_score}!\n<size=32>Spacja / klik — wróć do gniazda</size>"
        : $"Koniec gry — wynik: {_score}\n<size=32>Spacja / klik — wróć do gniazda</size>");
      EpisodeEnded?.Invoke();
    }

    /// <summary>Po śmierci: usuwa przeszkody i odlatuje do gniazda, które wjeżdża z prawej strony.</summary>
    private void BeginReturn()
    {
      State = GameState.Returning;
      _returnTime = 0f;
      _pitstopPending = false;
      _pitstopResting = false;
      _hud?.SetStatus(string.Empty);

      spawner?.ResetSpawner();
      if (bird != null)
      {
        var start = bird.transform.position;
        _returnY = Mathf.Clamp(start.y, GameWorld.GroundTopY + 0.4f, GameWorld.CeilingBottomY - 0.5f);
        _returnVy = 0f;
        bird.ResetBird(new Vector3(GameWorld.BirdX, _returnY, 0f));
        bird.SetControllable(false);
      }

      _nest?.BeginArrival(15f, false);
    }

    private void UpdateReturn(float dt)
    {
      if (FlyToNest(dt))
      {
        ShowReadyState();
      }
    }

    /// <summary>
    /// Wspólny lot do gniazda (powrót po śmierci i dolot do pitstopu): świat przyspiesza, potem
    /// zwalnia, ptak nad gniazdem obniża lot i siada. Zwraca true po wylądowaniu.
    /// </summary>
    private bool FlyToNest(float dt)
    {
      _returnTime += dt;
      if (_nest == null || bird == null)
      {
        return true;
      }

      // Świat przyspiesza, a potem zwalnia wraz ze zbliżaniem się gniazda.
      var distance = _nest.DistanceToHome;
      var targetSpeed = Mathf.Clamp((distance * 1.4f) + 0.6f, 0.6f, 8f);
      GameWorld.SpeedMultiplier = Mathf.MoveTowards(GameWorld.SpeedMultiplier, targetSpeed / GameWorld.BaseScrollSpeed, dt * 5f);

      // Ptak leci nad gniazdo, w ostatnim metrze obniża lot i siada.
      var landing = distance < 2.2f;
      var targetY = landing ? GameWorld.BirdStartY : GameWorld.BirdStartY + 1.1f + (Mathf.Sin(_returnTime * 3f) * 0.12f);
      var newY = Mathf.SmoothDamp(_returnY, targetY, ref _returnVy, landing ? 0.35f : 0.5f);
      bird.MoveManually(new Vector3(GameWorld.BirdX, newY, 0f), _returnVy);
      _returnY = newY;

      return _nest.HasArrived && Mathf.Abs(newY - GameWorld.BirdStartY) < 0.06f;
    }

    // ------------------------------------------------------------------ pitstop

    private void BeginPitstop()
    {
      State = GameState.Pitstop;
      _pitstopResting = false;
      _returnTime = 0f;
      _shownCountdown = -1;
      _hud?.SetStatus(string.Empty);

      if (bird != null)
      {
        var start = bird.transform.position;
        _returnY = Mathf.Clamp(start.y, GameWorld.GroundTopY + 0.4f, GameWorld.CeilingBottomY - 0.5f);
        _returnVy = 0f;
        bird.ResetBird(new Vector3(GameWorld.BirdX, _returnY, 0f));
        bird.SetControllable(false);
      }

      _nest?.BeginArrival(15f, true);
    }

    private void UpdatePitstop(float dt)
    {
      if (!_pitstopResting)
      {
        if (FlyToNest(dt))
        {
          BeginRest();
        }

        return;
      }

      _restTimer += dt;

      // Leczenie: +1 HP co chwilę, aż do pełnego zdrowia.
      if (Health < MaxHealth)
      {
        _healTimer -= dt;
        if (_healTimer <= 0f)
        {
          _healTimer = 0.6f;
          Health++;
          _hud?.SetHealth(Health);
          if (bird != null)
          {
            FxBurst.Spawn(bird.transform.position + (Vector3.up * 0.3f), 8, PickupInfo.Color(PickupKind.Heart), PrimitiveType.Sphere, 0.13f, 2.2f, 0.9f, -1.5f, Vector3.up);
          }
        }
      }

      var remaining = Mathf.Max(0f, RestDuration - _restTimer);
      var countdown = Mathf.CeilToInt(remaining);
      if (countdown != _shownCountdown)
      {
        _shownCountdown = countdown;
        var season = SeasonController.Instance != null ? SeasonInfo.Name(SeasonController.Instance.Current) : string.Empty;
        _hud?.SetStatus(
          $"PITSTOP\n<size=34>Pora roku: {season}   •   zdrowie odnowione</size>\n<size=30>Wylot za {countdown} s   (Spacja — wcześniej)</size>");
      }

      var canSkip = _restTimer >= SkipAfter && Health >= MaxHealth;
      if (remaining <= 0f || (canSkip && FlapInput.WasPressedThisFrame()))
      {
        EndPitstop();
      }
    }

    private void BeginRest()
    {
      _pitstopResting = true;
      _restTimer = 0f;
      _healTimer = 0.9f;
      _shownCountdown = -1;
      GameWorld.SpeedMultiplier = 1f;
      _nest?.SetPitstopSign(true);

      if (bird != null)
      {
        bird.ResetBird(new Vector3(GameWorld.BirdX, GameWorld.BirdStartY, 0f));
        bird.SetControllable(false);
      }

      var seasons = SeasonController.Instance;
      if (seasons != null)
      {
        seasons.SetSeason(SeasonInfo.Next(seasons.Current));
        _hud?.ShowPopup($"Pora roku: {SeasonInfo.Name(seasons.Current)}", new Color(1f, 0.95f, 0.7f));
      }
    }

    /// <summary>Koniec odpoczynku: ptak wylatuje, a rury znów się pojawiają.</summary>
    private void EndPitstop()
    {
      State = GameState.Playing;
      _pitstopResting = false;
      _pitstopPending = false;
      _nextPitstop += PitstopInterval;
      _invulnerableUntil = Time.time + 1.2f;
      _hud?.SetStatus(string.Empty);
      _nest?.SetPitstopSign(false);

      if (spawner != null)
      {
        spawner.HoldSpawning = false;
        spawner.RestartAfterPitstop(7f);
      }

      if (bird != null)
      {
        bird.ResetBird(new Vector3(GameWorld.BirdX, GameWorld.BirdStartY, 0f));
        bird.SetControllable(true);
        bird.Flap();
      }

    }

    /// <summary>Etykieta w rogu: pora roku i punktacja następnego pitstopu.</summary>
    private void UpdateInfoLabel()
    {
      var seasons = SeasonController.Instance;
      var season = seasons != null ? SeasonInfo.Name(seasons.Current) : string.Empty;
      var effect = seasons != null ? SeasonEffects.Description(seasons.Current) : string.Empty;
      var info = _pitstopPending ? $"{season}\n{effect}\nPitstop za chwilę" : $"{season}\n{effect}\nPitstop za {Mathf.Max(0, _nextPitstop - _pipesPassed)} słupków";
      if (info != _lastInfo)
      {
        _lastInfo = info;
        _hud.SetInfo(info);
      }
    }

    private void ShowReadyState()
    {
      State = GameState.Ready;
      _crowd?.Clear();
      _score = 0;
      _streak = 0;
      _pipesPassed = 0;
      Health = MaxHealth;
      _nextPitstop = PitstopInterval;
      _pitstopPending = false;
      _pitstopResting = false;
      spawner?.ResetSpawner();
      _nest?.ResetNest();
      if (bird != null)
      {
        bird.ResetBird(new Vector3(GameWorld.BirdX, GameWorld.BirdStartY, 0f));
        bird.SetControllable(false);
      }

      RefreshHud();
      _hud?.SetStatus($"Flappy Bird Arena\n<size=32>{(_bot != null ? $"Sterowanie: {ControlModeInfo.Name(Control)} — start automatyczny" : "Spacja / klik — wylot z gniazda")}   •   {MaxHealth} HP   •   Esc — pauza</size>");
    }

    private void RefreshHud()
    {
      if (_hud == null)
      {
        return;
      }

      _hud.SetScore(_score, false);
      _hud.SetBest(_bestScore);
      _hud.SetHealth(Health);
    }
  }
}
