USE master;
GO

-- 1. XÓA VÀ TẠO LẠI DATABASE SẠCH 100%
IF DB_ID('MusicAppDB') IS NOT NULL
BEGIN
    ALTER DATABASE MusicAppDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE MusicAppDB;
END
GO

CREATE DATABASE MusicAppDB;
GO

USE MusicAppDB;
GO

-- 2. TẠO CÁC BẢNG CƠ BẢN
CREATE TABLE settings (
    [key] VARCHAR(100) PRIMARY KEY,
    [value] NVARCHAR(MAX)
);
CREATE TABLE password_resets (
    email VARCHAR(100) NOT NULL,
    token VARCHAR(255) NOT NULL,
    created_at DATETIME DEFAULT GETDATE(),
    PRIMARY KEY (email)
);
CREATE TABLE users (
    id INT PRIMARY KEY IDENTITY(1,1),
    name NVARCHAR(100) NOT NULL,
    email VARCHAR(100) UNIQUE NOT NULL,
    password VARCHAR(255) NOT NULL,
    is_admin BIT DEFAULT 0,
    preferences NVARCHAR(MAX),
    remember_token VARCHAR(100),
    created_at DATETIME DEFAULT GETDATE(),
    updated_at DATETIME DEFAULT GETDATE()
);
CREATE TABLE artists (
    id INT PRIMARY KEY IDENTITY(1,1),
    name NVARCHAR(150) NOT NULL,
    image NVARCHAR(255),
    created_at DATETIME DEFAULT GETDATE(),
    updated_at DATETIME DEFAULT GETDATE()
);
CREATE TABLE genres (
    id INT PRIMARY KEY IDENTITY(1,1),
    name NVARCHAR(100) NOT NULL
);

-- 3. TẠO CÁC BẢNG CÓ LIÊN KẾT (KHÓA NGOẠI)
CREATE TABLE albums (
    id INT PRIMARY KEY IDENTITY(1,1),
    artist_id INT,
    name NVARCHAR(150) NOT NULL,
    cover NVARCHAR(255),
    created_at DATETIME DEFAULT GETDATE(),
    updated_at DATETIME DEFAULT GETDATE(),
    CONSTRAINT FK_albums_artists FOREIGN KEY (artist_id) REFERENCES artists(id) ON DELETE SET NULL
);
CREATE TABLE songs (
    id INT PRIMARY KEY IDENTITY(1,1),
    album_id INT,
    artist_id INT,
    genre_id INT,
    title NVARCHAR(200) NOT NULL,
    length FLOAT,
    track INT,
    disc INT,
    lyrics NVARCHAR(MAX),
    path NVARCHAR(255) NOT NULL,
    image NVARCHAR(255),
    play_count INT DEFAULT 0,
    mtime INT,
    created_at DATETIME DEFAULT GETDATE(),
    updated_at DATETIME DEFAULT GETDATE(),
    CONSTRAINT FK_songs_albums FOREIGN KEY (album_id) REFERENCES albums(id) ON DELETE SET NULL,
    CONSTRAINT FK_songs_artists FOREIGN KEY (artist_id) REFERENCES artists(id) ON DELETE NO ACTION,
    CONSTRAINT FK_songs_genres FOREIGN KEY (genre_id) REFERENCES genres(id) ON DELETE SET NULL
);
CREATE TABLE interactions (
    id BIGINT PRIMARY KEY IDENTITY(1,1),
    user_id INT NOT NULL,
    song_id INT NOT NULL,
    liked BIT DEFAULT 0,
    play_count INT DEFAULT 0,
    created_at DATETIME DEFAULT GETDATE(),
    updated_at DATETIME DEFAULT GETDATE(),
    CONSTRAINT FK_interactions_users FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    CONSTRAINT FK_interactions_songs FOREIGN KEY (song_id) REFERENCES songs(id) ON DELETE CASCADE
);
CREATE TABLE playlists (
    id INT PRIMARY KEY IDENTITY(1,1),
    user_id INT NOT NULL,
    name NVARCHAR(150) NOT NULL,
    rules NVARCHAR(MAX),
    created_at DATETIME DEFAULT GETDATE(),
    updated_at DATETIME DEFAULT GETDATE(),
    CONSTRAINT FK_playlists_users FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);
CREATE TABLE playlist_song (
    playlist_id INT NOT NULL,
    song_id INT NOT NULL,
    PRIMARY KEY (playlist_id, song_id),
    CONSTRAINT FK_playlistSong_playlists FOREIGN KEY (playlist_id) REFERENCES playlists(id) ON DELETE CASCADE,
    CONSTRAINT FK_playlistSong_songs FOREIGN KEY (song_id) REFERENCES songs(id) ON DELETE CASCADE
);

