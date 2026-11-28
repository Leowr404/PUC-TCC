using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Gerencia músicas, efeitos sonoros (SFX), looping e integração com Configuracoes e MixerPrincipal
public class AudioManager : MonoBehaviour
{
    [Serializable]
    public struct LevelMusicEntry
    {
        [Tooltip("Nome exato da cena no Build Settings (ex: Level1, Level2, BossArena).")]
        public string sceneName;
        [Tooltip("Música de fundo específica para essa cena.")]
        public AudioClip musicClip;
    }

    public static AudioManager instancia;

    [Tooltip("Opcional: se ficar vazio, o AudioManager cria as AudioSources sozinho.")]
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource sfxSource;
    [SerializeField] AudioSource loopingSfxSource;

    [Header("Ajuste de Volume")]
    [Tooltip("Multiplica o volume da música (ex: 0.25 = bem mais baixo, 0.5 = metade).")]
    [Range(0f, 1f)]
    [SerializeField] float musicVolumeMultiplier = 0.25f;

    [Tooltip("Multiplica o volume dos efeitos (ex: 0.15 = bem mais baixo, 0.5 = metade).")]
    [Range(0f, 1f)]
    [SerializeField] float sfxVolumeMultiplier = 0.15f;

    public const string SFXVolumeKey = "SFXVolume";
    public const string MusicVolumeKey = "MusicVolume";

    [Header("Músicas por Nível / Cena")]
    [SerializeField] string menuSceneName = "Menu";
    [Tooltip("Defina músicas específicas para cada nível/cena. Se uma cena não estiver aqui, usa backgroundMusicGameplay.")]
    [SerializeField] List<LevelMusicEntry> levelMusicList = new List<LevelMusicEntry>();

    [Header("Faixas De Audios")]
    public AudioClip Hit;
    public AudioClip BossDeath;
    public AudioClip elevadorSubindo;
    public AudioClip ventiladorLigando;
    public AudioClip puzzleResolvido;

    [Header("Player Sons")]
    public AudioClip andar;
    public AudioClip atirarGrampo;
    public AudioClip empurrar;
    public AudioClip pegarFerramenta;

    [Header("Boss Sons")]
    public AudioClip bossAndando;
    public AudioClip bossAtirando;
    public AudioClip bossRecarregando;
    public AudioClip bossDanoGrampo;

    [Header("Músicas Padrão")]
    public AudioClip backgroundMusicMenu;
    public AudioClip backgroundMusicGameplay;
    public AudioClip musicaElevador;

    [Header("UI Sons")]
    public AudioClip ClickButton;
    public AudioClip MouseEnter;
    public AudioClip MouseClick;

    private readonly Dictionary<string, AudioClip> levelMusicLookup = new Dictionary<string, AudioClip>();

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;

        if (GetComponents<MonoBehaviour>().Length == 1)
        {
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Debug.LogWarning("AudioManager: coloque este componente num GameObject só dele para a música não cortar entre cenas.", this);
        }

        RebuildLevelMusicLookup();

        var mixer = Resources.Load<AudioMixer>("MixerPrincipal");
        var grupoMusica = Grupo(mixer, "Musica");
        var grupoEfeitos = Grupo(mixer, "Efeitos");

        musicSource = Preparar(musicSource, "Musica", grupoMusica);
        sfxSource = Preparar(sfxSource, "SFX", grupoEfeitos);
        if (sfxSource != null)
        {
            sfxSource.ignoreListenerPause = true;
        }
        loopingSfxSource = Preparar(loopingSfxSource, "SFX Loop", grupoEfeitos);

        AplicarMultiplicadorMusica();
        AplicarMultiplicadorSFX();
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void Start()
    {
        Configuracoes.AplicarAudio();
        AplicarMultiplicadorMusica();
        AplicarMultiplicadorSFX();
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnValidate()
    {
        AplicarMultiplicadorMusica();
        AplicarMultiplicadorSFX();
        RebuildLevelMusicLookup();
    }

    // Monta um dicionário rápido para buscar a música de cada cena sem percorrer a lista toda vez
    private void RebuildLevelMusicLookup()
    {
        levelMusicLookup.Clear();
        if (levelMusicList == null) return;

        for (int i = 0; i < levelMusicList.Count; i++)
        {
            LevelMusicEntry entry = levelMusicList[i];
            if (!string.IsNullOrWhiteSpace(entry.sceneName) && entry.musicClip != null)
            {
                levelMusicLookup[entry.sceneName.Trim()] = entry.musicClip;
            }
        }
    }

    // Retorna a música configurada para a cena informada (ou null se usar a padrão)
    public AudioClip GetMusicForScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName)) return null;
        return levelMusicLookup.TryGetValue(sceneName.Trim(), out AudioClip clip) ? clip : null;
    }

    public void AplicarMultiplicadorMusica()
    {
        if (musicSource != null) musicSource.volume = musicVolumeMultiplier;
    }

    public void AplicarMultiplicadorSFX()
    {
        if (sfxSource != null) sfxSource.volume = sfxVolumeMultiplier;
        if (loopingSfxSource != null) loopingSfxSource.volume = sfxVolumeMultiplier;
    }

    static AudioMixerGroup Grupo(AudioMixer mixer, string nome)
    {
        if (mixer == null) return null;
        var grupos = mixer.FindMatchingGroups(nome);
        if (grupos == null || grupos.Length == 0)
        {
            Debug.LogWarning("AudioManager: grupo \"" + nome + "\" não encontrado no MixerPrincipal.");
            return null;
        }
        return grupos[0];
    }

    AudioSource Preparar(AudioSource fonte, string nome, AudioMixerGroup grupo)
    {
        if (fonte == null)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(transform, false);
            fonte = go.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;
        }
        if (grupo != null && fonte.outputAudioMixerGroup == null) fonte.outputAudioMixerGroup = grupo;
        return fonte;
    }

    public float GetSavedVolume(string key) =>
        key == MusicVolumeKey ? Configuracoes.VolumeMusica * musicVolumeMultiplier : Configuracoes.VolumeEfeitos * sfxVolumeMultiplier;

    public void SetSFXVolume(float volume)
    {
        Configuracoes.VolumeEfeitos = volume;
        Configuracoes.AplicarAudio();
        AplicarMultiplicadorSFX();
    }

    public void SetMusicVolume(float volume)
    {
        Configuracoes.VolumeMusica = volume;
        Configuracoes.AplicarAudio();
        AplicarMultiplicadorMusica();
    }

    public void SaveSettings() => Configuracoes.Salvar();

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForLevel(scene.name);
    }

    // Escolhe e toca a música adequada para o nível/cena informado
    public void PlayMusicForLevel(string sceneName)
    {
        if (!string.IsNullOrEmpty(menuSceneName) && sceneName == menuSceneName)
        {
            PlayMusic(backgroundMusicMenu);
            return;
        }

        AudioClip specificClip = GetMusicForScene(sceneName);
        if (specificClip != null)
        {
            PlayMusic(specificClip);
            return;
        }

        PlayMusic(backgroundMusicGameplay);
    }

    public void PlayMusic(AudioClip clip, bool forceRestart = false)
    {
        if (clip == null || musicSource == null) return;
        if (!forceRestart && musicSource.clip == clip && musicSource.isPlaying) return;

        AplicarMultiplicadorMusica();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlaySFX(AudioClip clip, bool loop = false)
    {
        if (clip == null) return;

        if (loop)
        {
            if (loopingSfxSource == null) return;
            loopingSfxSource.volume = sfxVolumeMultiplier;
            loopingSfxSource.clip = clip;
            loopingSfxSource.loop = true;
            loopingSfxSource.Play();
        }
        else
        {
            if (sfxSource == null) return;
            sfxSource.volume = sfxVolumeMultiplier;
            sfxSource.PlayOneShot(clip);
        }
    }

    public void TocarPegarFerramenta()
    {
        if (pegarFerramenta != null)
        {
            PlaySFX(pegarFerramenta);
        }
    }

    public void TocarVentiladorLigando()
    {
        if (ventiladorLigando != null)
        {
            PlaySFX(ventiladorLigando);
        }
    }

    public void TocarPuzzleResolvido()
    {
        if (puzzleResolvido != null)
        {
            PlaySFX(puzzleResolvido);
        }
    }

    public void TocarClique(AudioClip clip = null) => PlaySFX(clip != null ? clip : ClickButton);
    public void TocarSelecao(AudioClip clip = null) => PlaySFX(clip != null ? clip : MouseEnter);

    public void StopLoopingSFX()
    {
        if (loopingSfxSource == null) return;
        loopingSfxSource.Stop();
        loopingSfxSource.loop = false;
    }

    void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
        }
    }
}