using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Experimental.Rendering.Universal;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("# Game Object")]
    public Player player;
    public ObjectManager objectManager;
    public LevelUp uiLevelUp;
    public Pause pause;
    public Result uiResult;
    public GameObject enemyCleaner;

    [Header("# Game Control")]
    public bool isLive;
    public bool IsEnding { get; private set; }
    private bool choosingUpgrade;
    public float gameTime;
    public float maxGameTime = 300; // set max time of the 1 game

    [Header("# Player info")]
    public float health;
    public float maxHealth = 100;
    public int level = 0;
    public int kill = 0;
    public int exp = 0;
    public int[] nextExp;

    PixelPerfectCamera pixelCamera;
    int referenceWidth, referenceHeight, lastWidth, lastHeight;

    void Awake()
    {
        instance = this;
        Camera main = Camera.main;
        if (main == null) return;
        pixelCamera = main.GetComponent<PixelPerfectCamera>();
        if (pixelCamera == null) return;
        referenceWidth = pixelCamera.refResolutionX;
        referenceHeight = pixelCamera.refResolutionY;
        FitTerrain();
    }

    void FitTerrain()
    {
        if (pixelCamera == null || (lastWidth == Screen.width && lastHeight == Screen.height)) return;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        if (lastWidth <= 0 || lastHeight <= 0) return;

        // URP chooses the smaller integer zoom on the two axes. Keep the normal
        // reference size where possible, reserving one source pixel per edge for snapping.
        int ppu = pixelCamera.assetsPPU;
        int zoom = Mathf.Max(Mathf.CeilToInt((float)lastWidth / (Reposition.TileWidth * ppu - 2)),
                             Mathf.CeilToInt((float)lastHeight / (Reposition.TileHeight * ppu - 2)));
        pixelCamera.refResolutionX = Mathf.Min(referenceWidth, lastWidth / zoom);
        pixelCamera.refResolutionY = Mathf.Min(referenceHeight, lastHeight / zoom);
    }

    public void GameStart()
    {
        if (IsEnding) return;
        health = maxHealth;
        uiLevelUp.Select(0); // set standart weapon
        ResumeGame();

        AudioManager.instance.PlayBgm(true);
        AudioManager.instance.PlaySfx(AudioManager.Sfx.Select);
    }

    public void GameOver()
    {
        if (IsEnding) return;
        IsEnding = true;
        StartCoroutine(GameOverRoutine());
    }

    IEnumerator GameOverRoutine()
    {
        isLive = false;

        yield return new WaitForSeconds(0.5f);

        uiResult.gameObject.SetActive(true);
        uiResult.Lose();
        StopGame();

        AudioManager.instance.PlayBgm(false);
        AudioManager.instance.PlaySfx(AudioManager.Sfx.Lose);
    }

    public void GameWon()
    {
        if (IsEnding) return;
        IsEnding = true;
        StartCoroutine(GameWonRoutine());
    }

    IEnumerator GameWonRoutine()
    {
        isLive = false;
        enemyCleaner.transform.position = player.transform.position;
        enemyCleaner.SetActive(true);

        yield return new WaitForSeconds(0.5f);

        uiResult.Win();
        uiResult.gameObject.SetActive(true);
        StopGame();

        AudioManager.instance.PlayBgm(false);
        AudioManager.instance.PlaySfx(AudioManager.Sfx.Win);
    }

    public void GameRetry()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(0);
    }

    void Update()
    {
        FitTerrain();
        if (IsEnding) return;
        if (!isLive)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && pause.IsPaused)
                pause.Hide();
            return;
        } 

        gameTime += Time.deltaTime; // update time each frame

        if (gameTime > maxGameTime)
        {
           //Debug.Log("gameTime = " + gameTime);
            gameTime = maxGameTime;
            GameWon();
            return;
        }
        
        if (Input.GetKeyDown(KeyCode.Escape))
            pause.Show();
    }

    public void GetExp()
    {
        // Other deaths from this physics step can arrive after Show has paused time.
        if (IsEnding || (!isLive && !choosingUpgrade)) return;
        kill++;
        exp++;
        if (!choosingUpgrade) TryLevelUp();
    }

    private bool TryLevelUp()
    {
        int threshold = nextExp[Mathf.Min(level, nextExp.Length - 1)];
        if (exp < threshold) return false;

        exp -= threshold;
        level++;
        choosingUpgrade = true;
        uiLevelUp.Show();
        return true;
    }

    public void FinishUpgrade()
    {
        if (!choosingUpgrade || IsEnding) return;
        choosingUpgrade = false;
        if (!TryLevelUp()) ResumeGame();
    }

    // when leveling up / menu use pause game function 
    public void StopGame()
    {
        isLive = false;
        Time.timeScale = 0;
    }

    // unpause game
    public void ResumeGame()
    {
        if (IsEnding || choosingUpgrade) return;
        isLive = true;
        Time.timeScale = 1;
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
