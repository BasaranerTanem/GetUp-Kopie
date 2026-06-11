using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// Main game manager that controls the flow of the game.
public class GameManager : MonoBehaviour
{
    //---------------------Singleton pattern-----------------

    public static GameManager Instance;

    //--------------------current game state-----------------
    public GameState state;

    //triggered when the game state changes
    public static event Action<GameState> OnGameStateChanged;

    //-----------------------Director-----------------------
    //coach animations
    public PlayableDirector coachDirector;

    // timeline asset for outro animation
    public TimelineAsset outroTimeline;
    //timeline for current level's coach animation
    TimelineAsset _currentCoachTimeline;
    //Coroutine reference for player wait timer
    Coroutine _playerWaitRoutine;
    bool _ignoreNextDirectorStopped;

    //----------------------Level Stats----------------------
    public LevelData[] levels;
    public int currentLevelIndex = 0;

    //-----------------------Player Turn---------------------
    public float PlayerTurnDuration = 5.0f;

    //----------------------Break Panel-----------------------
    // UI Panel that shows countdown
    [SerializeField] BreakPanel breakPanel;
    // coroutine reference for break timer
    Coroutine _breakRoutine;
    [SerializeField] AudioSource reminderAudio;
    [SerializeField] AudioClip tenSecondsWarningClip;
    bool _tenSecondWarningPlayed;


    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Debug.Log("GameManager started");
        // read settings (from the slider) for break duration

        // Read break minutes from Scene A
        int breakMinutes = GameSettings.BreakMinutes;
        // is shiort break mode enabled?
        bool useShortBreak = GameSettings.UseShortBreak;

        // If value is zero or negative, set default 
        if (breakMinutes <= 0)
        {
            Debug.LogWarning("BreakMinutes was 0 or not set. Defaulting to 1 minute for testing.");
            breakMinutes = 1;
        }
            // Clamp slider-driven value to allowed range (1-45)
        breakMinutes = Mathf.Clamp(breakMinutes, 1, 45);
        GameSettings.BreakMinutes = breakMinutes;

        // Log the final break duration (short break mode may override later)
        if (useShortBreak)
            Debug.Log("Break duration will be overridden to 10 seconds (short break enabled).");
        else
            Debug.Log($"Break duration set to {breakMinutes} minutes ({breakMinutes * 60} seconds).");


        // Log the final break duration
        Debug.Log($"Break duration set to {breakMinutes} minutes ({breakMinutes * 60} seconds).");

        // Store internally in seconds
        int breakSeconds = breakMinutes * 60;

        if (coachDirector == null)
        {
            Debug.LogError("PlayableDirector (coachDirector) not assigned.");
            return;
        }
        // Subscribe to Timeline end events
        coachDirector.stopped += OnDirectorStopped; // one callback for all timelines
        LoadLevel(currentLevelIndex); // load the level's data
        // Start the first state when scene loads
        UpdateGameState(GameState.CoachTurn);
    }
    void OnDestroy()
    {
        // Unsubscribe from Timeline end events
        if (coachDirector != null)
            coachDirector.stopped -= OnDirectorStopped;
    }

    //-----------------State Machine----------------------------
    // update the game state and handle transitions
    public void UpdateGameState(GameState newState)
    {
        Debug.Log($"UpdateGameState called: {newState} (was {state})");

        // Stop any running player and break timer if we change state
        if (_playerWaitRoutine != null)
        {
            StopCoroutine(_playerWaitRoutine);
            _playerWaitRoutine = null;
        }
        if (_breakRoutine != null)
        {
            StopCoroutine(_breakRoutine);
            _breakRoutine = null;
        }

        state = newState;
        switch (newState)
        {

            case GameState.CoachTurn:
                handleCoachTurn();
                break;
            case GameState.PlayerTurn:
                handlePlayerTurn();
                break;
            case GameState.Outro:
                handleOutro();
                break;
            case GameState.Break:
                handleBreak();
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(newState), newState, null);
        }
        // notify other systems
        OnGameStateChanged?.Invoke(newState);
    }

    // ----------------State Handlers--------------------

    //plays coach demonstration 
    void handleCoachTurn()
    {
        PlayTimeline(_currentCoachTimeline, "CoachTurn timeline is not set for this level.");

    }

    //starts player turn timer
    void handlePlayerTurn()
    {
        Debug.Log("PlayerTurn started. Waiting for player to complete.");
        _playerWaitRoutine = StartCoroutine(PlayerTurnTimer());
        // TODO: maybe use fitness sdk instead
    }
    //play outro animation (currently always the same)
    private void handleOutro()
    {
        PlayTimeline(outroTimeline, "Outro timeline is not assigned.");
    }

    // display break panel and start countdown
    private void handleBreak()
    {
        if (breakPanel == null)
        {
            Debug.LogError("breakPanel not assigned in GameManager.");
            GoToNextLevelOrEnd();
            return;
        }

        int breakMinutes = GameSettings.BreakMinutes;

        // If unset or invalid, default to 1 minute and clamp to 1-45
        if (breakMinutes <= 0)
            breakMinutes = 1;
        breakMinutes = Mathf.Clamp(breakMinutes, 1, 45);

        float breakSeconds = GameSettings.UseShortBreak ? 10f : breakMinutes * 60f;
        if (GameSettings.UseShortBreak)
            Debug.Log("Short break mode active: using 10 seconds for the break.");

        _tenSecondWarningPlayed = false;

        breakPanel.Show();
        _breakRoutine = StartCoroutine(BreakTimer(breakSeconds));
    }

    // -----------------Timeline Playback--------------------

    //prevent unwanted transitions when stop() is triggered
    void PlayTimeline(TimelineAsset asset, string missingError)
    {
        if (asset == null)
        {
            Debug.LogError(missingError);
            return;
        }

        // Ensure ONLY this director is driving the character
        if (coachDirector.state == PlayState.Playing)
        {
            _ignoreNextDirectorStopped = true;
            coachDirector.Stop();
        }

        coachDirector.playableAsset = asset;
        coachDirector.time = 0;
        coachDirector.Play();
    }

    //----------------Coroutines--------------------------

    IEnumerator PlayerTurnTimer()
    {
        // Simulate player turn duration
        yield return new WaitForSeconds(PlayerTurnDuration);
        OnPlayerTurnCompleted();
    }



    IEnumerator BreakTimer(float seconds)
    {
        float t = seconds;

        while (t > 0f)
        {
            breakPanel.SetTime(t);

            // Play reminder once at 10 seconds remaining
            if (!_tenSecondWarningPlayed && t <= 10f)
            {
                _tenSecondWarningPlayed = true;

                if (reminderAudio != null && tenSecondsWarningClip != null)
                    reminderAudio.PlayOneShot(tenSecondsWarningClip);
            }

            yield return null;
            t -= Time.deltaTime;
        }

        breakPanel.SetTime(0f);
        breakPanel.Hide();

        GoToNextLevelOrEnd();
    }




    // ----------------Transition Logic--------------------

    void OnPlayerTurnCompleted()
    {
        Debug.Log("Player turn finished. Transitioning to Outro Timeline.");

        UpdateGameState(GameState.Outro);
    }

    // called when a timeline finishes
    void OnDirectorStopped(PlayableDirector director)
    {
        if (_ignoreNextDirectorStopped)
        {
            _ignoreNextDirectorStopped = false;
            return;
        }

        Debug.Log($"Director stopped while state = {state}, time={director.time}");

        // Coach timeline ended -> go to PlayerTurn
        if (state == GameState.CoachTurn)
        {
            Debug.Log("CoachTurn timeline finished. Transitioning to PlayerTurn.");
            UpdateGameState(GameState.PlayerTurn);
            return;
        }

        // Outro timeline ended -> break
        if (state == GameState.Outro)
        {
            Debug.Log("Outro timeline finished. Transitioning to Break.");

            UpdateGameState(GameState.Break);
            return;
        }

    }

    //------------Level Management----------------
    void LoadLevel(int index)
    {
        if (levels == null || levels.Length == 0) // check if levels are assigned
        {
            Debug.LogError("No levels assigned in GameManager.");
            return;
        }
        // clamp index to valid range and load the levels timeline and player turn duration
        index = Mathf.Clamp(index, 0, levels.Length - 1);

        currentLevelIndex = index;
        _currentCoachTimeline = levels[index].coachTimeline;
        PlayerTurnDuration = levels[index].playerTurnDuration;
    }

    void GoToNextLevelOrEnd()
    {
        int next = currentLevelIndex + 1;
        if (next < levels.Length)
        {
            LoadLevel(next);
            UpdateGameState(GameState.CoachTurn);
        }
        else
        {
            Debug.Log("All levels finished.");
        }
    }



}

// possible game states
public enum GameState
{
    CoachTurn,
    PlayerTurn,
    Outro,
    Break
}
