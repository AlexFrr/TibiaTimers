using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Media.Control;

// What Spotify is playing right now, read from Windows' own media controls (the panel next to the volume pop-up).
// No Spotify login, nothing is sent anywhere. Call Read() from a background thread.
static class NowPlaying
{
    public class Info
    {
        public string Title = "", Artist = "", Album = "", App = "";
        public TimeSpan Position, Duration;
        public DateTime PositionAtUtc;    // when Position was true
        public bool Playing;
        public byte[] Cover;              // picture bytes (png / jpg) or null
        public string CoverKey = "";      // changes with the song

        // where the song is now (Spotify only tells Windows the position now and then)
        public TimeSpan Now
        {
            get
            {
                TimeSpan p = Position;
                if (Playing) p += DateTime.UtcNow - PositionAtUtc;
                if (Duration > TimeSpan.Zero && p > Duration) p = Duration;
                return p < TimeSpan.Zero ? TimeSpan.Zero : p;
            }
        }
        public TimeSpan Left { get { return Duration > TimeSpan.Zero ? Duration - Now : TimeSpan.Zero; } }
    }

    static GlobalSystemMediaTransportControlsSessionManager mgr;
    static string lastCoverKey = "";
    static byte[] lastCover;

    public static string LastError = "";

    // onlySpotify = false: whatever is playing (browser, other players) when Spotify isn't
    public static Info Read(bool onlySpotify)
    {
        try
        {
            if (mgr == null) mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask());
            GlobalSystemMediaTransportControlsSession pick = null;
            foreach (GlobalSystemMediaTransportControlsSession s in mgr.GetSessions())
            {
                string app = s.SourceAppUserModelId ?? "";
                bool spotify = app.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0;
                if (spotify) { pick = s; break; }
                if (!onlySpotify && pick == null) pick = s;
            }
            if (pick == null && !onlySpotify) pick = mgr.GetCurrentSession();
            if (pick == null) return null;

            GlobalSystemMediaTransportControlsSessionMediaProperties props = Wait(pick.TryGetMediaPropertiesAsync().AsTask());
            if (props == null || string.IsNullOrEmpty(props.Title)) return null;
            Info i = new Info();
            i.App = pick.SourceAppUserModelId ?? "";
            i.Title = props.Title ?? "";
            i.Artist = props.Artist ?? "";
            i.Album = props.AlbumTitle ?? "";
            GlobalSystemMediaTransportControlsSessionTimelineProperties tl = pick.GetTimelineProperties();
            i.Position = tl.Position;
            i.Duration = tl.EndTime - tl.StartTime;
            i.PositionAtUtc = tl.LastUpdatedTime.UtcDateTime;
            if (i.PositionAtUtc.Year < 2000) i.PositionAtUtc = DateTime.UtcNow;
            GlobalSystemMediaTransportControlsSessionPlaybackInfo pb = pick.GetPlaybackInfo();
            i.Playing = pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            i.CoverKey = i.Title + "|" + i.Artist + "|" + i.Album;
            if (i.CoverKey == lastCoverKey && lastCover != null) i.Cover = lastCover;
            else if (props.Thumbnail != null)
            {
                try
                {
                    using (Windows.Storage.Streams.IRandomAccessStreamWithContentType rs = Wait(props.Thumbnail.OpenReadAsync().AsTask()))
                    using (Stream st = rs.AsStreamForRead())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        st.CopyTo(ms);
                        i.Cover = ms.ToArray();
                    }
                    lastCover = i.Cover;
                    lastCoverKey = i.CoverKey;
                }
                catch { }
            }
            LastError = "";
            return i;
        }
        catch (Exception ex)
        {
            LastError = ex.GetType().Name + ": " + ex.Message;
            mgr = null;
            return null;
        }
    }

    static T Wait<T>(Task<T> t)
    {
        if (!t.Wait(3000)) throw new TimeoutException("Windows media controls didn't answer");
        return t.Result;
    }
}
