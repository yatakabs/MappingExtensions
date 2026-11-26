using System.Linq;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using HarmonyLib;
using IPA;
using IPA.Loader;
using IPA.Logging;

namespace MappingExtensions
{
    [Plugin(RuntimeOptions.DynamicInit)]
    public class Plugin
    {
        private readonly PluginMetadata _metadata;
        private readonly Harmony _harmony;

        internal static Logger Log { get; private set; } = null!;
        internal static bool active;
#if LEGATO_BEFORE_MULTIPLAYER
        internal static bool Requires360Movement { get; private set; }
#endif

        [Init]
        public Plugin(Logger logger, PluginMetadata metadata)
        {
            Log = logger;
            _metadata = metadata;
            _harmony = new Harmony("com.kyle1413.BeatSaber.MappingExtensions");
        }

        [OnEnable]
        public void OnEnable()
        {
            SongCore.Collections.RegisterCapability("Mapping Extensions");
            SongCore.Collections.RegisterCapability("Mapping Extensions-Precision Placement");
            SongCore.Collections.RegisterCapability("Mapping Extensions-Extra Note Angles");
            SongCore.Collections.RegisterCapability("Mapping Extensions-More Lanes");
            _harmony.PatchAll(_metadata.Assembly);
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        [OnDisable]
        public void OnDisable()
        {
            SongCore.Collections.DeregisterCapability("Mapping Extensions");
            SongCore.Collections.DeregisterCapability("Mapping Extensions-Precision Placement");
            SongCore.Collections.DeregisterCapability("Mapping Extensions-Extra Note Angles");
            SongCore.Collections.DeregisterCapability("Mapping Extensions-More Lanes");
            _harmony.UnpatchSelf();
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            active = false;
#if LEGATO_BEFORE_MULTIPLAYER
            Requires360Movement = false;
#endif
        }

        private static void OnActiveSceneChanged(Scene previousScene, Scene newScene)
        {
            var newSceneName = newScene.name;
#if LEGATO_BEFORE_MULTIPLAYER
            if (newSceneName == "MenuViewControllers" || newSceneName == BS_Utils.SceneNames.Menu)
#else
            if (newSceneName == BS_Utils.SceneNames.Menu)
#endif
            {
                active = false;
#if LEGATO_BEFORE_MULTIPLAYER
                Requires360Movement = false;
#endif
            }
            else if (newSceneName == BS_Utils.SceneNames.Game)
            {
                CheckActivation();
            }
        }

        private static void CheckActivation()
        {
            if (!BS_Utils.Plugin.LevelData.IsSet)
            {
#if !LEGATO_BEFORE_MULTIPLAYER
                active = false;
#endif
                return;
            }

            var gameplayCoreSceneSetupData = BS_Utils.Plugin.LevelData.GameplayCoreSceneSetupData;
#if LEGATO_BEFORE_MULTIPLAYER
            PrepareLegacyLevel(gameplayCoreSceneSetupData?.difficultyBeatmap);
#else
            var difficultyData = SongCore.Collections.GetCustomLevelSongDifficultyData(Legato.Gameplay.GameplaySceneAccess.Key(gameplayCoreSceneSetupData));
            active = difficultyData != null && HasMappingExtensionsRequirement(difficultyData.additionalDifficultyData._requirements);
#endif
        }

#if LEGATO_BEFORE_MULTIPLAYER
        internal static void PrepareLegacyLevel(IDifficultyBeatmap? difficultyBeatmap)
        {
            Requires360Movement = difficultyBeatmap?.parentDifficultyBeatmapSet.beatmapCharacteristic.requires360Movement == true;
            var difficultyData = difficultyBeatmap == null ? null : SongCore.Collections.GetCustomLevelSongDifficultyData(difficultyBeatmap);
            active = HasMappingExtensionsRequirement(difficultyData?.additionalDifficultyData._requirements);
        }
#endif

        internal static bool HasMappingExtensionsRequirement(IEnumerable<string>? requirements)
        {
            return requirements != null && requirements.Any(r => r != null && r.StartsWith("Mapping Extensions", System.StringComparison.Ordinal));
        }

        public static void ForceActivateForSong()
        {
            active = true;
        }
    }
}
