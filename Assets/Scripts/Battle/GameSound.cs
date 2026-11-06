using LuckyRoll.ArtAssets;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Every battle sound goes through here, using the cue names in the audio library.
    /// The gameplay code owns the timing, so nothing also plays from an animation event.
    /// </summary>
    public static class GameSound
    {
        public const string ThrowDice = "throw_dice";
        public const string DiceHit = "dice_hit";
        public const string DiceMiss = "dice_miss";
        public const string Dash = "dash";
        public const string FootstepStone = "footstep_stone";
        public const string FootstepWood = "footstep_wood";
        public const string PlayerHurt = "player_hurt";
        public const string PlayerDeath = "player_death";
        public const string LootCoin = "loot_coin";
        public const string LootUpgrade = "loot_upgrade";
        public const string UiClick = "ui_click";
        public const string UiHover = "ui_hover";
        public const string UiBack = "ui_back";
        public const string UiDeny = "ui_deny";
        public const string EnemyHit = "enemy_hit";
        public const string EnemyDeath = "enemy_death";
        public const string BlastNormal = "blast_normal";
        public const string BlastLucky = "blast_lucky";
        public const string LuckyReady = "lucky_ready";
        public const string Curse = "curse";
        public const string Bust = "bust";
        public const string RoomClear = "room_clear";
        public const string DoorOpen = "door_open";
        public const string BossWarning = "boss_warning";
        public const string SpawnWarning = "spawn_warning";
        public const string Bell = "bell_108";

        public const string MusicMenu = "music_menu";
        public const string MusicChina = "music_combat_china";
        public const string MusicVegas = "music_combat_vegas";
        public const string MusicJapan = "music_combat_japan";
        public const string MusicBoss = "music_boss";
        public const string MusicDeath = "music_death";
        public const string MusicVictory = "music_victory";
        const string MusicHurt = "music_hurt";

        static LuckyAudioPlayer player;
        static AudioSource accentSource;
        static AudioSource voiceSource;

        public static void Init(GameObject host, GameAudioLibrary library)
        {
            player = host.AddComponent<LuckyAudioPlayer>();
            player.library = library;
            accentSource = host.AddComponent<AudioSource>();
            accentSource.playOnAwake = false;
            voiceSource = host.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
        }

        public static void Play(string cue)
        {
            player.PlayCue(cue);
        }

        public static void StopMusic()
        {
            player.StopMusic();
        }

        public static void PlayVoice(AudioClip clip)
        {
            voiceSource.clip = clip;
            voiceSource.Play();
        }

        public static void StopVoice()
        {
            voiceSource.Stop();
        }

        /// <summary>
        /// A short sting over the music. The library marks it as music, and playing it that way
        /// would stop the battle track, so it gets its own source.
        /// </summary>
        public static void PlayHurtAccent()
        {
            GameAudioCue cue = player.library.Find(MusicHurt);
            accentSource.PlayOneShot(cue.variations[0], player.masterVolume * player.musicVolume * cue.volume);
        }
    }
}
