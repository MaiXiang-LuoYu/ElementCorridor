// ============================================================
// ProjectUtilitiesV2.cs -- Relative-Path Build & Data Validator
// Zero hardcoded machine paths (fixes v0.08 F:/Unity/* issue).
// ============================================================
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using ElementCorridor.Domain;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ElementCorridor.Editor
{
    public static class ProjectUtilitiesV2
    {
        [MenuItem("ElementCorridor V2/校验数据与化学规则")]
        public static void ValidateCatalog()
        {
            var catalog = new MvpCatalog();
            var cards = catalog.GetAllCards();
            var ids = new HashSet<string>();
            int errors = 0;

            for (int i = 0; i < cards.Count; i++)
            {
                CardDefinition c = cards[i];
                if (string.IsNullOrEmpty(c.Id) || !ids.Add(c.Id))
                {
                    Debug.LogError("[Validator] Duplicate or empty Card ID: " + c.Id);
                    errors++;
                }
            }

            var staffs = catalog.GetAllStaffs();
            for (int i = 0; i < staffs.Count; i++)
            {
                StaffDefinition s = staffs[i];
                for (int k = 0; k < s.StarterDeckCardIds.Count; k++)
                {
                    if (catalog.GetCard(s.StarterDeckCardIds[k]) == null)
                    {
                        Debug.LogError("[Validator] Staff " + s.Id + " references missing card " + s.StarterDeckCardIds[k]);
                        errors++;
                    }
                }
            }

            if (errors == 0)
                Debug.Log("[Validator] PASSED: " + cards.Count + " cards, " + staffs.Count + " staffs validated.");
            else
                Debug.LogError("[Validator] FAILED with " + errors + " errors.");
        }

        [MenuItem("ElementCorridor V2/构建 Windows 64 位版本")]
        public static void BuildWindows64()
        {
            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows64"));
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

            PlayerSettings.productName = "元素回廊 V2";
            PlayerSettings.companyName = "ElementCorridor";
            PlayerSettings.bundleVersion = "2.0.0-m1";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Main.unity" },
                locationPathName = Path.Combine(buildDir, "ElementCorridorV2.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed: " + report.summary.result);

            Debug.Log("[BuildV2] Succeeded: " + opts.locationPathName);
        }
    }
}
#endif
