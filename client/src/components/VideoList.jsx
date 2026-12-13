import { useEffect, useState } from "react";
import ReactMarkdown from "react-markdown";
import { getVideos, deleteVideo, generateSummary } from "../api/videos";

function VideoList({ refreshKey }) {
  const [videos, setVideos] = useState([]);
  const [selected, setSelected] = useState(null);
  const [quality, setQuality] = useState("720p");
  const [summaryBusy, setSummaryBusy] = useState(false);
  const [summaryError, setSummaryError] = useState("");

  useEffect(() => {
    getVideos().then(setVideos);
  }, [refreshKey]);

  function selectVideo(video) {
    setSelected(video);
    setSummaryError("");
    if (!video.qualities.includes(quality)) {
      setQuality(video.qualities[0]);
    }
  }

  async function handleDelete(e, video) {
    e.stopPropagation(); // do not select the video when clicking Delete

    if (!window.confirm(`Delete "${video.title}"?`)) return;

    // close the player first, so the file is not in use
    if (selected?.id === video.id) setSelected(null);

    try {
      await deleteVideo(video.id);
      setVideos(videos.filter((v) => v.id !== video.id));
    } catch (err) {
      alert(err.message);
    }
  }

  async function handleSummary() {
    setSummaryBusy(true);
    setSummaryError("");

    try {
      const result = await generateSummary(selected.id);

      if (result.summaryStatus !== "Ready") {
        throw new Error("Summary failed. Please try again.");
      }

      const updated = {
        ...selected,
        summary: result.summary,
        summaryStatus: result.summaryStatus,
      };
      setSelected(updated);
      setVideos(videos.map((v) => (v.id === updated.id ? updated : v)));
    } catch (err) {
      setSummaryError(err.message);
    } finally {
      setSummaryBusy(false);
    }
  }

  return (
    <div className="card">
      <h2>Lectures</h2>

      {selected && (
        <div className="player">
          <h3>{selected.title}</h3>
          <p>{selected.description}</p>

          <select value={quality} onChange={(e) => setQuality(e.target.value)}>
            {selected.qualities.map((q) => (
              <option key={q} value={q}>
                {q}
              </option>
            ))}
          </select>

          <video
            key={`${selected.id}-${quality}`}
            controls
            autoPlay
            src={`/api/videos/${selected.id}/stream/${quality}`}
          />

          <div className="summary">
            <h4>AI summary</h4>

            {selected.summary ? (
              <ReactMarkdown>{selected.summary}</ReactMarkdown>
            ) : (
              <p className="muted">No summary yet.</p>
            )}

            {selected.canDelete && (
              <button
                className="btn btn-outline"
                onClick={handleSummary}
                disabled={summaryBusy}
              >
                {summaryBusy
                  ? "Generating..."
                  : selected.summary
                  ? "Regenerate summary"
                  : "Generate summary"}
              </button>
            )}

            {summaryError && <p className="message error">{summaryError}</p>}
          </div>
        </div>
      )}

      {videos.length === 0 && <p>No videos yet.</p>}

      <ul className="video-list">
        {videos.map((v) => (
          <li
            key={v.id}
            className={selected?.id === v.id ? "active" : ""}
            onClick={() => selectVideo(v)}
          >
            <strong>{v.title}</strong>
            <div className="item-right">
              <span>{new Date(v.createdAt).toLocaleDateString()}</span>
              {v.canDelete && (
                <button
                  className="btn-delete"
                  onClick={(e) => handleDelete(e, v)}
                >
                  Delete
                </button>
              )}
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}

export default VideoList;