/* ============================================================
   MUSIC-PLAYER.JS — JavaScript điều khiển phát nhạc & lyrics
   Tách từ Site.Master inline scripts + Tối ưu hiệu năng
   ============================================================ */

// Biến toàn cục
var currentSongId = null;
var currentTitle = "";
var currentArtist = "";
var currentCover = "";
var hasCountedPlay = false;
var lyricsCache = {};

// Biến điều khiển phát nhạc Spotify
var playlist = [];
var currentPlaylistIndex = -1;
var isShuffle = false;
var repeatMode = 'off'; // 'off' | 'all' | 'one'
var isDraggingProgress = false;
var isDraggingVolume = false;
var currentVolume = 1.0;
var isMuted = false;

// Biến đồng bộ lyrics
var currentParsedLyrics = [];
var lastSyncedIndex = -1;
var cachedTheaterLines = [];
var cachedSidebarLines = [];
var userScrollingTheater = false;
var userScrollingSidebar = false;
var rafId = null;
var isLyricsViewOpen = false; // Tối ưu: theo dõi trạng thái lyrics view

// ===================== 1. PHÁT BÀI HÁT =====================
function playSong(audioUrl, title, artist, coverUrl, songId) {
    try {
        currentSongId = songId || null;
        currentTitle = title || "Chưa rõ tên";
        currentArtist = artist || "Chưa rõ ca sĩ";
        currentCover = coverUrl || "Uploads/Images/default-artist.jpg";
        hasCountedPlay = false;

        // Cập nhật vị trí trong playlist
        buildPlaylist();
        if (currentSongId) {
            for (var i = 0; i < playlist.length; i++) {
                if (playlist[i].songId === currentSongId) {
                    currentPlaylistIndex = i;
                    break;
                }
            }
        }

        // Chuẩn hóa đường dẫn tuyệt đối
        var appRoot = window.__appRoot || '/';
        var cleanAudioUrl = audioUrl;
        if (cleanAudioUrl && !cleanAudioUrl.startsWith('http://') && !cleanAudioUrl.startsWith('https://') && !cleanAudioUrl.startsWith('/')) {
            cleanAudioUrl = appRoot + cleanAudioUrl;
        }
        var encodedAudioUrl = encodeURI(cleanAudioUrl);

        var cleanCoverUrl = currentCover;
        if (cleanCoverUrl && !cleanCoverUrl.startsWith('http://') && !cleanCoverUrl.startsWith('https://') && !cleanCoverUrl.startsWith('/')) {
            cleanCoverUrl = appRoot + cleanCoverUrl;
        }

        // Cập nhật giao diện thanh phát nhạc
        updateElement('currentTitle', currentTitle);
        updateElement('currentArtist', currentArtist);
        updateImgSrc('currentCover', cleanCoverUrl);

        // Cập nhật Sidebar
        updateElement('sidebarSongTitle', currentTitle);
        updateElement('sidebarSongArtist', currentArtist);

        // Cập nhật Theater View
        updateElement('theaterTitle', currentTitle);
        updateElement('theaterArtist', currentArtist);
        updateImgSrc('theaterCover', cleanCoverUrl);

        // Reset thanh tiến trình
        updateProgressBar(0, 0);

        // Phát nhạc
        var audio = document.getElementById('mainAudio');
        if (audio) {
            var source = document.getElementById('audioSource');
            if (source) source.src = encodedAudioUrl;
            audio.src = encodedAudioUrl;
            audio.load();
            var playPromise = audio.play();
            if (playPromise !== undefined) {
                playPromise.then(function () {
                    updatePlayPauseUI(true);
                }).catch(function (error) {
                    console.log("Audio play prevented: ", error);
                    updatePlayPauseUI(false);
                });
            }
        }

        // Cập nhật trạng thái nút lời bài hát bên phải
        if (currentSongId && lyricsCache[currentSongId] !== undefined) {
            var cachedVal = lyricsCache[currentSongId];
            updateLyricsButtonState(!!(cachedVal && cachedVal.trim().length > 0));
        } else {
            updateLyricsButtonState(false);
        }

        // Tải lời bài hát ngầm
        if (currentSongId) {
            loadSongLyrics(currentSongId);
        }
    } catch (err) {
        console.error("Lỗi khi phát bài hát:", err);
    }
}

// Helper cập nhật element
function updateElement(id, text) {
    var el = document.getElementById(id);
    if (el) el.innerText = text;
}
function updateImgSrc(id, src) {
    var el = document.getElementById(id);
    if (el) el.src = src;
}

// ===================== CẬP NHẬT TRẠNG THÁI NÚT LỜI BÀI HÁT =====================
function updateLyricsButtonState(hasLyrics) {
    var btn = document.getElementById('btnToggleLyrics');
    if (!btn) return;

    if (hasLyrics) {
        btn.disabled = false;
        btn.removeAttribute('disabled');
        btn.classList.remove('disabled');
        btn.setAttribute('aria-disabled', 'false');
        btn.title = "Bật/Tắt Lời bài hát bên phải (~20% màn hình)";
    } else {
        btn.disabled = true;
        btn.setAttribute('disabled', 'disabled');
        btn.classList.add('disabled');
        btn.setAttribute('aria-disabled', 'true');
        btn.title = "Bài hát này chưa có lời bài hát";

        // Nếu sidebar đang mở thì tự động đóng lại
        var sidebar = document.getElementById('lyricsSidebar');
        if (sidebar && sidebar.classList.contains('open')) {
            closeLyricsSidebar();
        }
    }
}

// ===================== 2. TẢI LỜI BÀI HÁT =====================
function loadSongLyrics(songId, callback) {
    if (lyricsCache[songId] !== undefined) {
        var cached = lyricsCache[songId];
        var hasCachedLyrics = !!(cached && cached.trim().length > 0);
        renderLyrics(cached);
        updateLyricsButtonState(hasCachedLyrics);
        if (callback) callback(cached);
        return;
    }

    showLoadingLyrics();

    // Thêm timestamp để Edge và các trình duyệt luôn lấy dữ liệu mới, không dùng cache cũ
    var handlerUrl = window.__lyricsUrl + '?songId=' + encodeURIComponent(songId) + '&_t=' + new Date().getTime();
    fetch(handlerUrl)
        .then(function (res) { return res.json(); })
        .then(function (data) {
            var lyricsText = (data && data.success && data.lyrics) ? data.lyrics : "";
            lyricsCache[songId] = lyricsText;
            var hasLyrics = !!(lyricsText && lyricsText.trim().length > 0);
            renderLyrics(lyricsText);
            updateLyricsButtonState(hasLyrics);
            if (callback) callback(lyricsText);
        })
        .catch(function (err) {
            console.error('Lỗi tải lời bài hát:', err);
            renderLyrics("");
            updateLyricsButtonState(false);
            if (callback) callback("");
        });
}

function showLoadingLyrics() {
    var loadingHtml = '<div class="empty-lyrics-notice"><span class="empty-icon">⏳</span><p>Đang tải lời bài hát...</p></div>';
    var sbBody = document.getElementById('sidebarLyricsBody');
    var thBody = document.getElementById('theaterLyricsBody');
    if (sbBody) sbBody.innerHTML = loadingHtml;
    if (thBody) thBody.innerHTML = loadingHtml;
    cachedTheaterLines = [];
    cachedSidebarLines = [];
}

// ===================== 3. PHÂN TÍCH LRC =====================
function parseLRC(lrcText) {
    if (!lrcText) return null;
    var lines = lrcText.replace(/\r\n/g, '\n').split('\n');
    var result = [];
    var timeRegex = /\[(\d{1,2}):(\d{2})(?:\.(\d{1,3}))?\]/g;
    var hasAnyTimestamp = false;

    for (var i = 0; i < lines.length; i++) {
        var line = lines[i].trim();
        if (!line) continue;

        var matches = [];
        var match;
        while ((match = timeRegex.exec(line)) !== null) {
            var minutes = parseInt(match[1], 10);
            var seconds = parseInt(match[2], 10);
            var milliseconds = match[3] ? parseInt(match[3], 10) : 0;
            if (match[3] && match[3].length === 2) milliseconds *= 10;
            var totalTime = minutes * 60 + seconds + (milliseconds / 1000);
            matches.push(totalTime);
            hasAnyTimestamp = true;
        }

        var cleanText = line.replace(/\[\d{1,2}:\d{2}(?:\.\d{1,3})?\]/g, '').trim();
        if (matches.length > 0) {
            for (var j = 0; j < matches.length; j++) {
                result.push({ time: matches[j], text: cleanText });
            }
        }
    }

    if (!hasAnyTimestamp || result.length === 0) return null;
    result.sort(function (a, b) { return a.time - b.time; });
    return result;
}

// ===================== 4. TUA NHẠC KHI CLICK VÀO CÂU HÁT =====================
function seekAudioToLyric(timeSeconds) {
    var audio = document.getElementById('mainAudio');
    if (audio) {
        audio.currentTime = timeSeconds;
        audio.play();
        lastSyncedIndex = -1;
        userScrollingTheater = false;
        userScrollingSidebar = false;
    }
}

// ===================== 5. BINARY SEARCH — O(log n) =====================
function findActiveIndex(currentTime) {
    var arr = currentParsedLyrics;
    if (!arr || arr.length === 0) return -1;
    var lo = 0, hi = arr.length - 1, result = -1;
    while (lo <= hi) {
        var mid = (lo + hi) >>> 1;
        if (arr[mid].time <= currentTime) {
            result = mid;
            lo = mid + 1;
        } else {
            hi = mid - 1;
        }
    }
    return result;
}

// ===================== 6. SMOOTH SCROLL =====================
function smoothScrollTo(container, targetElement, duration) {
    if (!container || !targetElement) return;
    var targetTop = targetElement.offsetTop - (container.clientHeight / 2) + (targetElement.offsetHeight / 2);
    var startTop = container.scrollTop;
    var distance = targetTop - startTop;
    if (Math.abs(distance) < 3) return;
    var startTime = null;
    function step(timestamp) {
        if (!startTime) startTime = timestamp;
        var elapsed = timestamp - startTime;
        var progress = Math.min(elapsed / duration, 1);
        var ease = progress < 0.5
            ? 4 * progress * progress * progress
            : 1 - Math.pow(-2 * progress + 2, 3) / 2;
        container.scrollTop = startTop + distance * ease;
        if (progress < 1) requestAnimationFrame(step);
    }
    requestAnimationFrame(step);
}

// ===================== 7. DIFF-BASED UPDATE =====================
function updateLineClasses(lines, oldIndex, newIndex) {
    if (!lines || lines.length === 0) return;
    if (oldIndex < 0 || Math.abs(newIndex - oldIndex) > 6) {
        for (var i = 0; i < lines.length; i++) {
            applyDistClass(lines[i], i, newIndex);
        }
        return;
    }
    var start = Math.max(0, Math.min(oldIndex, newIndex) - 4);
    var end = Math.min(lines.length - 1, Math.max(oldIndex, newIndex) + 4);
    for (var i = start; i <= end; i++) {
        applyDistClass(lines[i], i, newIndex);
    }
}

function applyDistClass(el, idx, activeIndex) {
    if (!el) return;
    el.classList.remove('active', 'dist-1', 'dist-2', 'dist-far');
    if (idx === activeIndex) {
        el.classList.add('active');
    } else if (activeIndex >= 0) {
        var dist = Math.abs(idx - activeIndex);
        if (dist === 1) el.classList.add('dist-1');
        else if (dist === 2) el.classList.add('dist-2');
        else el.classList.add('dist-far');
    } else {
        el.classList.add('dist-1');
    }
}

// ===================== 8. ĐỒNG BỘ CHÍNH =====================
function syncLyricsWithTime(currentTime) {
    if (!currentParsedLyrics || currentParsedLyrics.length === 0) return;

    var activeIndex = findActiveIndex(currentTime);
    if (activeIndex === lastSyncedIndex) return;

    var oldIndex = lastSyncedIndex;

    // Theater View
    if (cachedTheaterLines.length > 0) {
        updateLineClasses(cachedTheaterLines, oldIndex, activeIndex);
        if (!userScrollingTheater && activeIndex >= 0 && cachedTheaterLines[activeIndex]) {
            var theaterContainer = document.getElementById('theaterLyricsBody');
            smoothScrollTo(theaterContainer, cachedTheaterLines[activeIndex], 400);
        }
    }

    // Sidebar
    if (cachedSidebarLines.length > 0) {
        updateLineClasses(cachedSidebarLines, oldIndex, activeIndex);
        if (!userScrollingSidebar && activeIndex >= 0 && cachedSidebarLines[activeIndex]) {
            var sidebarContainer = document.getElementById('sidebarLyricsBody');
            smoothScrollTo(sidebarContainer, cachedSidebarLines[activeIndex], 350);
        }
    }

    lastSyncedIndex = activeIndex;
    updateTheaterProgress(currentTime);
}

function updateTheaterProgress(currentTime) {
    var el = document.getElementById('theaterTimeDisplay');
    if (!el) return;
    var audio = document.getElementById('mainAudio');
    if (!audio || !isFinite(audio.duration)) return;
    el.textContent = formatTime(currentTime) + ' / ' + formatTime(audio.duration);
}

// ===================== 9. RAF LOOP — TỐI ƯU =====================
// Chỉ chạy 60fps khi lyrics view đang mở, dùng timeupdate khi đóng
function startSyncLoop() {
    if (rafId) return;
    if (!isLyricsViewOpen) return; // Không chạy RAF nếu lyrics đóng

    function tick() {
        var audio = document.getElementById('mainAudio');
        if (audio && !audio.paused && !audio.ended && isLyricsViewOpen) {
            syncLyricsWithTime(audio.currentTime);
            rafId = requestAnimationFrame(tick);
        } else {
            rafId = null; // Tự dừng khi không cần
        }
    }
    rafId = requestAnimationFrame(tick);
}

function stopSyncLoop() {
    if (rafId) {
        cancelAnimationFrame(rafId);
        rafId = null;
    }
}

// Fallback sync qua timeupdate (chạy ~4fps) khi lyrics đóng
function onTimeUpdate() {
    if (!isLyricsViewOpen && currentParsedLyrics.length > 0) {
        var audio = document.getElementById('mainAudio');
        if (audio) syncLyricsWithTime(audio.currentTime);
    }
}

// ===================== 10. SCROLL DETECTION =====================
function setupScrollDetection(containerId, setFlag) {
    var container = document.getElementById(containerId);
    if (!container) return;
    var timer = null;
    function onUserScroll() {
        setFlag(true);
        clearTimeout(timer);
        timer = setTimeout(function () { setFlag(false); }, 5000);
    }
    container.addEventListener('wheel', onUserScroll, { passive: true });
    container.addEventListener('touchmove', onUserScroll, { passive: true });
}

// ===================== 11. RENDER LYRICS =====================
function renderLyrics(lyricsText) {
    var sbBody = document.getElementById('sidebarLyricsBody');
    var thBody = document.getElementById('theaterLyricsBody');
    lastSyncedIndex = -1;
    cachedTheaterLines = [];
    cachedSidebarLines = [];

    if (!lyricsText || lyricsText.trim() === "") {
        currentParsedLyrics = [];
        var emptyHtmlSidebar = '<div class="empty-lyrics-notice"><span class="empty-icon">📝</span><p>Chưa có lời bài hát cho ca khúc này.<br/><span style="font-size:12px; color:#777;">Bạn có thể bổ sung trong trang Quản Lý!</span></p></div>';
        var emptyHtmlTheater = '<div class="empty-lyrics-notice" style="padding-top:100px;"><span class="empty-icon">📝</span><p style="font-size:22px; color:#fff; font-weight:700;">Chưa có lời bài hát cho ca khúc này.</p><p style="font-size:14px; color:#888;">Bạn có thể vào trang Quản Lý để thêm lời cho bài hát nhé!</p></div>';
        if (sbBody) sbBody.innerHTML = emptyHtmlSidebar;
        if (thBody) thBody.innerHTML = emptyHtmlTheater;
        return;
    }

    // Thử phân tích LRC
    var parsed = parseLRC(lyricsText);
    if (parsed && parsed.length > 0) {
        currentParsedLyrics = parsed;

        // Dùng DocumentFragment thay innerHTML để tối ưu DOM
        var theaterFrag = document.createDocumentFragment();
        var sidebarFrag = document.createDocumentFragment();

        parsed.forEach(function (item, idx) {
            var textToShow = escapeHtml(item.text);
            if (!textToShow) textToShow = "♪ ♪ ♪";

            var thLine = document.createElement('p');
            thLine.className = 'theater-line dist-1';
            thLine.innerHTML = textToShow;
            thLine.title = 'Bấm để phát từ đoạn này (' + formatTime(item.time) + ')';
            thLine.onclick = (function (t) { return function () { seekAudioToLyric(t); }; })(item.time);
            theaterFrag.appendChild(thLine);

            var sbLine = document.createElement('p');
            sbLine.className = 'sidebar-line dist-1';
            sbLine.innerHTML = textToShow;
            sbLine.title = 'Bấm để phát từ đoạn này';
            sbLine.onclick = (function (t) { return function () { seekAudioToLyric(t); }; })(item.time);
            sidebarFrag.appendChild(sbLine);
        });

        if (thBody) { thBody.innerHTML = ''; thBody.appendChild(theaterFrag); }
        if (sbBody) { sbBody.innerHTML = ''; sbBody.appendChild(sidebarFrag); }

        // Cache DOM elements
        cachedTheaterLines = thBody ? Array.prototype.slice.call(thBody.querySelectorAll('.theater-line')) : [];
        cachedSidebarLines = sbBody ? Array.prototype.slice.call(sbBody.querySelectorAll('.sidebar-line')) : [];

        // Đồng bộ ngay
        var audio = document.getElementById('mainAudio');
        if (audio) {
            syncLyricsWithTime(audio.currentTime);
            if (!audio.paused && isLyricsViewOpen) startSyncLoop();
        }
        return;
    }

    // Văn bản thường (không có timestamp)
    currentParsedLyrics = [];
    var stanzas = lyricsText.replace(/\r\n/g, '\n').split(/\n\s*\n/);
    var sidebarHtml = '';
    var theaterHtml = '';

    stanzas.forEach(function (stanza) {
        var lines = stanza.split('\n');
        sidebarHtml += '<div class="lyric-stanza">';
        theaterHtml += '<div class="theater-stanza">';
        lines.forEach(function (line) {
            var trimmed = line.trim();
            if (trimmed !== "") {
                sidebarHtml += '<p class="sidebar-line">' + escapeHtml(trimmed) + '</p>';
                theaterHtml += '<p class="theater-line" style="opacity: 0.85;">' + escapeHtml(trimmed) + '</p>';
            }
        });
        sidebarHtml += '</div>';
        theaterHtml += '</div>';
    });

    if (sbBody) sbBody.innerHTML = sidebarHtml;
    if (thBody) thBody.innerHTML = theaterHtml;
}

// ===================== UTILITY FUNCTIONS =====================
function formatTime(seconds) {
    var m = Math.floor(seconds / 60);
    var s = Math.floor(seconds % 60);
    return (m < 10 ? '0' : '') + m + ':' + (s < 10 ? '0' : '') + s;
}

// TỐI ƯU: dùng string replace thay vì tạo DOM element mỗi lần gọi
function escapeHtml(text) {
    return text
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
}

// ===================== SIDEBAR CONTROLS =====================
function toggleLyricsSidebar(e) {
    if (e) {
        if (e.preventDefault) e.preventDefault();
        if (e.stopPropagation) e.stopPropagation();
    }
    var btn = document.getElementById('btnToggleLyrics');
    if (btn && (btn.disabled || btn.classList.contains('disabled') || btn.getAttribute('aria-disabled') === 'true')) {
        return false; // Không cho phép mở nếu chưa có lời bài hát
    }
    var sidebar = document.getElementById('lyricsSidebar');
    if (sidebar && sidebar.classList.contains('open')) {
        closeLyricsSidebar();
    } else {
        openLyricsSidebar(e);
    }
    return false;
}

function openLyricsSidebar(e) {
    if (e) {
        if (e.preventDefault) e.preventDefault();
        if (e.stopPropagation) e.stopPropagation();
    }
    var btn = document.getElementById('btnToggleLyrics');
    if (btn && (btn.disabled || btn.classList.contains('disabled') || btn.getAttribute('aria-disabled') === 'true')) {
        return false; // Không cho phép mở nếu chưa có lời bài hát
    }
    var sidebar = document.getElementById('lyricsSidebar');
    if (sidebar) sidebar.classList.add('open');
    if (btn) btn.classList.add('active');
    isLyricsViewOpen = true;

    if (currentSongId) {
        loadSongLyrics(currentSongId, function () {
            var audio = document.getElementById('mainAudio');
            if (audio) {
                lastSyncedIndex = -1;
                syncLyricsWithTime(audio.currentTime);
                if (!audio.paused) startSyncLoop();
            }
        });
    }
    return false;
}

function closeLyricsSidebar() {
    var sidebar = document.getElementById('lyricsSidebar');
    var btn = document.getElementById('btnToggleLyrics');
    if (sidebar) sidebar.classList.remove('open');
    if (btn) btn.classList.remove('active');

    // Chỉ đóng lyrics view nếu theater cũng đóng
    var modal = document.getElementById('lyricsTheaterModal');
    if (!modal || !modal.classList.contains('active')) {
        isLyricsViewOpen = false;
        stopSyncLoop();
    }
}

// ===================== THEATER CONTROLS =====================
function openTheaterLyrics() {
    if (!currentSongId) {
        alert("Vui lòng chọn phát một bài hát trước để xem toàn cảnh lời bài hát nhé!");
        return;
    }

    var modal = document.getElementById('lyricsTheaterModal');
    if (modal) {
        modal.classList.add('active');
        document.body.style.overflow = 'hidden';
    }
    isLyricsViewOpen = true;

    loadSongLyrics(currentSongId, function () {
        var audio = document.getElementById('mainAudio');
        if (audio) {
            lastSyncedIndex = -1;
            syncLyricsWithTime(audio.currentTime);
            if (!audio.paused) startSyncLoop();
        }
    });
}

function closeTheaterLyrics() {
    var modal = document.getElementById('lyricsTheaterModal');
    if (modal) {
        modal.classList.remove('active');
        document.body.style.overflow = '';
    }

    // Chỉ đóng lyrics view nếu sidebar cũng đóng
    var sidebar = document.getElementById('lyricsSidebar');
    if (!sidebar || !sidebar.classList.contains('open')) {
        isLyricsViewOpen = false;
        stopSyncLoop();
    }
}

// ===================== ESC KEY HANDLER =====================
document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape' || e.keyCode === 27) {
        var modal = document.getElementById('lyricsTheaterModal');
        if (modal && modal.classList.contains('active')) {
            closeTheaterLyrics();
            return;
        }
        var sidebar = document.getElementById('lyricsSidebar');
        if (sidebar && sidebar.classList.contains('open')) {
            closeLyricsSidebar();
        }
    }
});

// ===================== SPOTIFY PLAYER CONTROLS (CHUẨN ẢNH 2) =====================

// 1. Quét danh sách bài hát từ trang
function buildPlaylist() {
    var cards = document.querySelectorAll('.song-card');
    if (!cards || cards.length === 0) return;

    var newPlaylist = [];
    var seenIds = {};

    cards.forEach(function (card) {
        var audioUrl = card.getAttribute('data-audio');
        var title = card.getAttribute('data-title');
        var artist = card.getAttribute('data-artist');
        var cover = card.getAttribute('data-cover');
        var id = card.getAttribute('data-id');

        // Fallback trích xuất nếu data attribute chưa có
        if (!audioUrl) {
            var onclickAttr = card.getAttribute('onclick') || '';
            var match = onclickAttr.match(/playSong\('([^']*)',\s*'([^']*)',\s*'([^']*)',\s*'([^']*)',\s*'([^']*)'\)/);
            if (match) {
                audioUrl = match[1];
                title = match[2];
                artist = match[3];
                cover = match[4];
                id = match[5];
            }
        }

        if (audioUrl && id && !seenIds[id]) {
            seenIds[id] = true;
            newPlaylist.push({
                audioUrl: audioUrl,
                title: title || 'Chưa rõ tên',
                artist: artist || 'Chưa rõ ca sĩ',
                coverUrl: cover || 'Uploads/Images/default-artist.jpg',
                songId: id
            });
        }
    });

    if (newPlaylist.length > 0) {
        playlist = newPlaylist;
        if (currentSongId) {
            for (var i = 0; i < playlist.length; i++) {
                if (playlist[i].songId === currentSongId) {
                    currentPlaylistIndex = i;
                    break;
                }
            }
        }
    }
}

// 2. Cập nhật icon Play / Pause
function updatePlayPauseUI(isPlaying) {
    var iconPlay = document.getElementById('iconPlay');
    var iconPause = document.getElementById('iconPause');
    var btn = document.getElementById('btnPlayPause');

    if (iconPlay && iconPause) {
        if (isPlaying) {
            iconPlay.style.display = 'none';
            iconPause.style.display = 'block';
            if (btn) btn.title = 'Tạm dừng (Pause)';
        } else {
            iconPlay.style.display = 'block';
            iconPause.style.display = 'none';
            if (btn) btn.title = 'Phát nhạc (Play)';
        }
    }
}

// 3. Bật / Tạm dừng
function togglePlayPause() {
    var audio = document.getElementById('mainAudio');
    if (!audio) return;

    if (!currentSongId || !audio.src) {
        buildPlaylist();
        if (playlist.length > 0) {
            var first = playlist[0];
            currentPlaylistIndex = 0;
            playSong(first.audioUrl, first.title, first.artist, first.coverUrl, first.songId);
            return;
        } else {
            alert('Vui lòng chọn một bài hát để bắt đầu nghe nhạc!');
            return;
        }
    }

    if (audio.paused) {
        audio.play().then(function () {
            updatePlayPauseUI(true);
        }).catch(function (err) {
            console.error('Lỗi khi phát tiếp:', err);
        });
    } else {
        audio.pause();
        updatePlayPauseUI(false);
    }
}

// 4. Bài tiếp theo
function playNextSong(isAuto) {
    buildPlaylist();
    if (playlist.length === 0) return;

    var audio = document.getElementById('mainAudio');

    // Chế độ lặp lại 1 bài khi hết bài
    if (repeatMode === 'one' && isAuto) {
        if (audio) {
            audio.currentTime = 0;
            audio.play();
            return;
        }
    }

    var nextIdx = 0;
    if (isShuffle) {
        if (playlist.length > 1) {
            do {
                nextIdx = Math.floor(Math.random() * playlist.length);
            } while (nextIdx === currentPlaylistIndex);
        } else {
            nextIdx = 0;
        }
    } else {
        nextIdx = currentPlaylistIndex + 1;
        if (nextIdx >= playlist.length) {
            if (repeatMode === 'all') {
                nextIdx = 0;
            } else if (isAuto) {
                // Tự động hết danh sách và không lặp all
                if (audio) audio.pause();
                updatePlayPauseUI(false);
                return;
            } else {
                nextIdx = 0; // Người dùng bấm thủ công thì quay vòng lại đầu
            }
        }
    }

    currentPlaylistIndex = nextIdx;
    var nextSong = playlist[nextIdx];
    if (nextSong) {
        playSong(nextSong.audioUrl, nextSong.title, nextSong.artist, nextSong.coverUrl, nextSong.songId);
    }
}

// 5. Bài trước đó
function playPrevSong() {
    var audio = document.getElementById('mainAudio');
    if (audio && audio.currentTime > 3) {
        audio.currentTime = 0;
        return;
    }

    buildPlaylist();
    if (playlist.length === 0) return;

    var prevIdx = currentPlaylistIndex - 1;
    if (prevIdx < 0) {
        prevIdx = playlist.length - 1;
    }

    currentPlaylistIndex = prevIdx;
    var prevSong = playlist[prevIdx];
    if (prevSong) {
        playSong(prevSong.audioUrl, prevSong.title, prevSong.artist, prevSong.coverUrl, prevSong.songId);
    }
}

// 6. Xáo trộn (Shuffle)
function toggleShuffle() {
    isShuffle = !isShuffle;
    var btn = document.getElementById('btnShuffle');
    if (btn) {
        btn.classList.toggle('active', isShuffle);
        btn.title = isShuffle ? 'Đang bật trộn bài (Click để tắt)' : 'Trộn bài ngẫu nhiên (Shuffle)';
    }
}

// 7. Lặp lại (Repeat: off -> all -> one -> off)
function toggleRepeat() {
    var btn = document.getElementById('btnRepeat');
    if (repeatMode === 'off') {
        repeatMode = 'all';
        if (btn) {
            btn.classList.add('active');
            btn.classList.remove('repeat-one');
            btn.title = 'Đang lặp toàn bộ danh sách (Click để lặp 1 bài)';
        }
    } else if (repeatMode === 'all') {
        repeatMode = 'one';
        if (btn) {
            btn.classList.add('active', 'repeat-one');
            btn.title = 'Đang lặp lại bài hiện tại (Click để tắt)';
        }
    } else {
        repeatMode = 'off';
        if (btn) {
            btn.classList.remove('active', 'repeat-one');
            btn.title = 'Lặp lại (Repeat)';
        }
    }
}

// 8. Format thời gian kiểu Spotify: 0:05, 2:56
function formatPlaybackTime(seconds) {
    if (isNaN(seconds) || seconds < 0) return '0:00';
    var m = Math.floor(seconds / 60);
    var s = Math.floor(seconds % 60);
    return m + ':' + (s < 10 ? '0' : '') + s;
}

// 9. Cập nhật thanh tiến trình
function updateProgressBar(cur, dur) {
    if (isDraggingProgress) return;

    var curTimeEl = document.getElementById('playerCurrentTime');
    var totalTimeEl = document.getElementById('playerTotalTime');
    var fillEl = document.getElementById('playerProgressFill');
    var thumbEl = document.getElementById('playerProgressThumb');

    if (curTimeEl) curTimeEl.innerText = formatPlaybackTime(cur);

    if (dur && !isNaN(dur) && dur > 0) {
        if (totalTimeEl) totalTimeEl.innerText = formatPlaybackTime(dur);
        var pct = Math.min(Math.max((cur / dur) * 100, 0), 100);
        if (fillEl) fillEl.style.width = pct + '%';
        if (thumbEl) thumbEl.style.left = pct + '%';
    } else {
        if (fillEl) fillEl.style.width = '0%';
        if (thumbEl) thumbEl.style.left = '0%';
    }
}

// 10. Sự kiện kéo/click thanh tua nhạc
function initProgressBarEvents() {
    var barWrap = document.getElementById('playerProgressBar');
    var fillEl = document.getElementById('playerProgressFill');
    var thumbEl = document.getElementById('playerProgressThumb');
    var curTimeEl = document.getElementById('playerCurrentTime');
    var audio = document.getElementById('mainAudio');

    if (!barWrap || !audio) return;

    function getPercentage(e) {
        var rect = barWrap.getBoundingClientRect();
        var clientX = e.clientX;
        if (e.touches && e.touches.length > 0) clientX = e.touches[0].clientX;
        var offsetX = clientX - rect.left;
        var pct = Math.min(Math.max(offsetX / rect.width, 0), 1);
        return pct;
    }

    barWrap.addEventListener('mousedown', function (e) {
        if (!audio.duration || isNaN(audio.duration)) return;
        isDraggingProgress = true;
        barWrap.classList.add('dragging');
        var pct = getPercentage(e);
        if (fillEl) fillEl.style.width = (pct * 100) + '%';
        if (thumbEl) thumbEl.style.left = (pct * 100) + '%';
        if (curTimeEl) curTimeEl.innerText = formatPlaybackTime(pct * audio.duration);
    });

    window.addEventListener('mousemove', function (e) {
        if (!isDraggingProgress || !audio.duration) return;
        var pct = getPercentage(e);
        if (fillEl) fillEl.style.width = (pct * 100) + '%';
        if (thumbEl) thumbEl.style.left = (pct * 100) + '%';
        if (curTimeEl) curTimeEl.innerText = formatPlaybackTime(pct * audio.duration);
    });

    window.addEventListener('mouseup', function (e) {
        if (!isDraggingProgress) return;
        isDraggingProgress = false;
        barWrap.classList.remove('dragging');
        if (audio.duration && !isNaN(audio.duration)) {
            var pct = getPercentage(e);
            audio.currentTime = pct * audio.duration;
            lastSyncedIndex = -1;
            syncLyricsWithTime(audio.currentTime);
        }
    });

    // Hỗ trợ Touch cho thiết bị cảm ứng
    barWrap.addEventListener('touchstart', function (e) {
        if (!audio.duration || isNaN(audio.duration)) return;
        isDraggingProgress = true;
        barWrap.classList.add('dragging');
        var pct = getPercentage(e);
        if (fillEl) fillEl.style.width = (pct * 100) + '%';
        if (thumbEl) thumbEl.style.left = (pct * 100) + '%';
    });

    window.addEventListener('touchmove', function (e) {
        if (!isDraggingProgress || !audio.duration) return;
        var pct = getPercentage(e);
        if (fillEl) fillEl.style.width = (pct * 100) + '%';
        if (thumbEl) thumbEl.style.left = (pct * 100) + '%';
    });

    window.addEventListener('touchend', function (e) {
        if (!isDraggingProgress) return;
        isDraggingProgress = false;
        barWrap.classList.remove('dragging');
    });
}

// 11. Sự kiện âm lượng
function initVolumeEvents() {
    var volWrap = document.getElementById('volumeBarWrap');
    var volFill = document.getElementById('volumeFill');
    var volThumb = document.getElementById('volumeThumb');
    var audio = document.getElementById('mainAudio');

    if (!volWrap || !audio) return;

    function setVolumeFromEvent(e) {
        var rect = volWrap.getBoundingClientRect();
        var clientX = e.clientX;
        if (e.touches && e.touches.length > 0) clientX = e.touches[0].clientX;
        var pct = Math.min(Math.max((clientX - rect.left) / rect.width, 0), 1);
        audio.volume = pct;
        currentVolume = pct;
        isMuted = (pct === 0);
        updateVolumeUI(pct);
    }

    volWrap.addEventListener('mousedown', function (e) {
        isDraggingVolume = true;
        volWrap.classList.add('dragging');
        setVolumeFromEvent(e);
    });

    window.addEventListener('mousemove', function (e) {
        if (!isDraggingVolume) return;
        setVolumeFromEvent(e);
    });

    window.addEventListener('mouseup', function () {
        if (!isDraggingVolume) return;
        isDraggingVolume = false;
        volWrap.classList.remove('dragging');
    });
}

function updateVolumeUI(pct) {
    var volFill = document.getElementById('volumeFill');
    var volThumb = document.getElementById('volumeThumb');
    var iconHigh = document.getElementById('iconVolumeHigh');
    var iconMute = document.getElementById('iconVolumeMute');

    if (volFill) volFill.style.width = (pct * 100) + '%';
    if (volThumb) volThumb.style.left = (pct * 100) + '%';

    if (iconHigh && iconMute) {
        if (pct === 0) {
            iconHigh.style.display = 'none';
            iconMute.style.display = 'block';
        } else {
            iconHigh.style.display = 'block';
            iconMute.style.display = 'none';
        }
    }
}

function toggleMute() {
    var audio = document.getElementById('mainAudio');
    if (!audio) return;

    if (isMuted) {
        audio.volume = currentVolume > 0 ? currentVolume : 1.0;
        isMuted = false;
        updateVolumeUI(audio.volume);
    } else {
        currentVolume = audio.volume;
        audio.volume = 0;
        isMuted = true;
        updateVolumeUI(0);
    }
}

// ===================== HORIZONTAL SONG SLIDERS (TRƯỢT TRÁI/PHẢI) =====================
function scrollSongSlider(sliderId, direction) {
    var slider = document.getElementById(sliderId);
    if (!slider) return;
    var cardWidth = 215; // 195px card + 20px gap
    var visibleCards = Math.max(1, Math.floor(slider.clientWidth / cardWidth));
    var scrollAmount = (visibleCards * cardWidth) || 600;

    slider.scrollBy({
        left: direction * scrollAmount,
        behavior: 'smooth'
    });
}

function initHorizontalSliders() {
    var sliders = document.querySelectorAll('.song-slider');
    sliders.forEach(function (slider) {
        // Hỗ trợ cuộn ngang mượt mà bằng con lăn chuột trên PC
        slider.addEventListener('wheel', function (e) {
            if (e.deltaY !== 0) {
                var maxScrollLeft = slider.scrollWidth - slider.clientWidth;
                if ((e.deltaY > 0 && slider.scrollLeft < maxScrollLeft - 1) ||
                    (e.deltaY < 0 && slider.scrollLeft > 1)) {
                    e.preventDefault();
                    slider.scrollBy({ left: e.deltaY * 1.5, behavior: 'auto' });
                }
            }
        }, { passive: false });
    });
}

// ===================== DOMContentLoaded =====================
document.addEventListener('DOMContentLoaded', function () {
    // Scroll detection
    setupScrollDetection('theaterLyricsBody', function (v) { userScrollingTheater = v; });
    setupScrollDetection('sidebarLyricsBody', function (v) { userScrollingSidebar = v; });

    // Khởi tạo danh sách bài hát & slider trượt ngang
    buildPlaylist();
    initHorizontalSliders();

    // Tự động re-init nếu UpdatePanel cập nhật dữ liệu
    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
            buildPlaylist();
            initHorizontalSliders();
        });
    }

    // Mặc định ban đầu làm mờ nút lời bài hát khi chưa có bài nào phát
    updateLyricsButtonState(false);

    // Khởi tạo các thanh kéo
    initProgressBarEvents();
    initVolumeEvents();

    var audio = document.getElementById('mainAudio');
    if (audio) {
        // Cập nhật giao diện Play/Pause
        audio.addEventListener('play', function () {
            updatePlayPauseUI(true);
            if (isLyricsViewOpen) {
                startSyncLoop();
            }
        });

        audio.addEventListener('pause', function () {
            updatePlayPauseUI(false);
            stopSyncLoop();
            syncLyricsWithTime(audio.currentTime);
        });

        // Cập nhật tổng thời gian khi load xong file nhạc
        audio.addEventListener('loadedmetadata', function () {
            updateProgressBar(audio.currentTime, audio.duration);
            var theaterTime = document.getElementById('theaterTimeDisplay');
            if (theaterTime) {
                theaterTime.innerText = formatPlaybackTime(audio.currentTime) + ' / ' + formatPlaybackTime(audio.duration);
            }
        });

        audio.addEventListener('durationchange', function () {
            updateProgressBar(audio.currentTime, audio.duration);
        });

        // Timeupdate: cập nhật progress bar & lyrics
        audio.addEventListener('timeupdate', function () {
            updateProgressBar(audio.currentTime, audio.duration);
            syncLyricsWithTime(audio.currentTime);
        });

        // Seeked → force re-sync
        audio.addEventListener('seeked', function () {
            lastSyncedIndex = -1;
            userScrollingTheater = false;
            userScrollingSidebar = false;
            syncLyricsWithTime(audio.currentTime);
        });

        // Ended → đếm lượt nghe & chuyển bài tiếp theo
        audio.addEventListener('ended', function () {
            stopSyncLoop();
            updatePlayPauseUI(false);

            // Ghi nhận lượt nghe
            if (currentSongId && !hasCountedPlay) {
                hasCountedPlay = true;
                var handlerUrl = window.__playCountUrl + '?songId=' + encodeURIComponent(currentSongId);
                fetch(handlerUrl, { method: 'POST' })
                    .then(function (res) { return res.json(); })
                    .then(function (data) {
                        if (data && data.success) {
                            console.log('Đã đếm thêm 1 lượt nghe hết bài ID: ' + data.songId + ' (Tổng: ' + data.play_count + ')');
                            var badges = document.querySelectorAll('.song-play-count-' + data.songId);
                            badges.forEach(function (badge) {
                                badge.innerText = data.play_count;
                            });
                        }
                    })
                    .catch(function (err) {
                        console.error('Lỗi cập nhật lượt nghe:', err);
                    });
            }

            // Tự động phát bài tiếp theo
            playNextSong(true);
        });
    }
});
