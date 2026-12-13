export async function getVideos() {
  const res = await fetch("/api/videos");
  if (!res.ok) return [];
  return await res.json(); // [{ id, title, description, createdAt, qualities, canDelete, summary, summaryStatus }]
}

export async function uploadVideo(file, title, description) {
  const formData = new FormData();
  formData.append("file", file);
  formData.append("title", title);
  formData.append("description", description);

  // do not set Content-Type here, the browser sets it for FormData
  const res = await fetch("/api/videos/upload", {
    method: "POST",
    body: formData,
  });

  if (!res.ok) throw new Error("Upload failed");
  return await res.json(); // { id, title, status }
}

export async function convertVideo(id) {
  const res = await fetch(`/api/videos/${id}/convert`, { method: "POST" });
  if (!res.ok) throw new Error("Conversion failed");
  return await res.json(); // { id, status, versions }
}

export async function deleteVideo(id) {
  const res = await fetch(`/api/videos/${id}`, { method: "DELETE" });
  if (!res.ok) throw new Error("Delete failed");
}

export async function generateSummary(id) {
  const res = await fetch(`/api/videos/${id}/summary`, { method: "POST" });
  if (!res.ok) throw new Error("Summary failed");
  return await res.json(); // { id, summaryStatus, summary }
}