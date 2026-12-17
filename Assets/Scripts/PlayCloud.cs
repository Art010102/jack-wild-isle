using System;
using System.Text;
using UnityEngine;

#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace WildIsle
{
    public class PlayCloud : MonoBehaviour
    {
        public const string Snapshot = "jack-wild-isle-main";
        public bool SignedIn { get; private set; }
        public string DisplayName { get; private set; }
        public bool Busy { get; private set; }

        public void Boot()
        {
            DisplayName = "";
            SignedIn = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            var settings = PlayGamesSettings.LoadInstance();
            if (settings == null || string.IsNullOrEmpty(settings.AppId))
            {
                Debug.Log("Wild Isle: Play Games App ID is empty. Window → Google Play Games → Setup.");
                return;
            }
            PlayGamesPlatform.DebugLogEnabled = false;
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnAuth);
#endif
        }

        public void SignIn()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var settings = PlayGamesSettings.LoadInstance();
            if (settings == null || string.IsNullOrEmpty(settings.AppId))
            {
                WildIsleApp.I.Ui.Toast("App ID: Window / Google Play Games / Setup");
                return;
            }
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.ManuallyAuthenticate(OnAuth);
#else
            SignedIn = false;
            DisplayName = "";
            WildIsleApp.I.Ui.Toast(Loc.T("local") + "  ·  com.artemiev.jackwildisle");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        void OnAuth(SignInStatus status)
        {
            SignedIn = status == SignInStatus.Success;
            if (SignedIn)
            {
                DisplayName = PlayGamesPlatform.Instance.GetUserDisplayName();
                WildIsleApp.I.Ui.Toast(Loc.T("signed") + ": " + DisplayName);
                Download();
            }
            else WildIsleApp.I.Ui.Toast(Loc.T("local"));
        }
#endif

        public void Upload(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!SignedIn) return;
            Busy = true;
            ISavedGameClient client = PlayGamesPlatform.Instance.SavedGame;
            client.OpenWithAutomaticConflictResolution(
                Snapshot,
                DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime,
                (openStatus, game) =>
                {
                    if (openStatus != SavedGameRequestStatus.Success)
                    {
                        Busy = false;
                        return;
                    }
                    var update = new SavedGameMetadataUpdate.Builder()
                        .WithUpdatedPlayedTime(TimeSpan.FromSeconds(Time.realtimeSinceStartup))
                        .Build();
                    client.CommitUpdate(game, update, Encoding.UTF8.GetBytes(json), (commitStatus, updated) =>
                    {
                        Busy = false;
                    });
                });
#endif
        }

        public void Download()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!SignedIn) return;
            Busy = true;
            ISavedGameClient client = PlayGamesPlatform.Instance.SavedGame;
            client.OpenWithAutomaticConflictResolution(
                Snapshot,
                DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime,
                (openStatus, game) =>
                {
                    if (openStatus != SavedGameRequestStatus.Success)
                    {
                        Busy = false;
                        return;
                    }
                    client.ReadBinaryData(game, (readStatus, bytes) =>
                    {
                        Busy = false;
                        if (readStatus != SavedGameRequestStatus.Success || bytes == null || bytes.Length == 0) return;
                        string json = Encoding.UTF8.GetString(bytes);
                        string local = SaveGame.ReadJson();
                        if (string.IsNullOrEmpty(local) || json.Length >= local.Length)
                        {
                            SaveGame.WriteJson(json);
                            WildIsleApp.I.Ui.Toast(Loc.T("cloud"));
                        }
                    });
                });
#endif
        }
    }
}
