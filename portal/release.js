const repository = "MauCastillo/cronicas-del-rey-demonio";
const download = document.getElementById("download");
const releases = document.getElementById("releases");
const packageName = "Cronicas-del-Rey-Demonio.apk";

async function loadReleases() {
  try {
    const response = await fetch("https://api.github.com/repos/" + repository + "/releases");
    if (!response.ok) return;
    const list = (await response.json()).filter(entry => !entry.draft && !entry.prerelease);
    const apk = list.find(entry => entry.assets.some(asset => asset.name === packageName));
    if (apk) download.href = apk.assets.find(asset => asset.name === packageName).browser_download_url;
    const items = list.slice(0, 6).map(entry => {
      const item = document.createElement("li");
      const link = document.createElement("a");
      link.href = entry.html_url;
      link.textContent = entry.name || entry.tag_name;
      item.append(link);
      return item;
    });
    releases.prepend(...items);
  } catch {
    // GitHub's releases page remains available if its API is offline.
  }
}

loadReleases();
