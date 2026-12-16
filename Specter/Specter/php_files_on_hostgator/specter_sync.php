<?php
// Deploy this file over HTTPS. Set the storage path outside public_html.
// Both SQLCipher files are transported inside one ZIP bundle.
declare(strict_types=1);

if (empty($_SERVER['HTTPS']) || $_SERVER['HTTPS'] === 'off') {
    http_response_code(400); exit('HTTPS required');
}

$root = '/home1/nadavrock/specter_data';
$maxBytes = 512 * 1024 * 1024;
$method = $_SERVER['REQUEST_METHOD'] ?? '';
$action = $_GET['action'] ?? '';

function fail_sync(int $status, string $message): void {
    http_response_code($status);
    header('Content-Type: application/json');
    echo json_encode(['error' => $message]);
    exit;
}
function valid_user(string $name): bool {
    return preg_match('/^[a-z0-9_-]{3,30}$/', $name) === 1;
}
function valid_hash(string $hash): bool {
    return strlen($hash) >= 40 && strlen($hash) <= 64 &&
        preg_match('/^[A-Za-z0-9+\/=]+$/', $hash) === 1;
}
if (!is_dir($root) && !mkdir($root, 0700, true)) fail_sync(500, 'Storage unavailable');

// One lock serializes account registration and credential reads.
$usersHandle = fopen($root . '/users.json', 'c+');
if (!$usersHandle || !flock($usersHandle, LOCK_EX)) fail_sync(500, 'Credentials unavailable');
$raw = stream_get_contents($usersHandle);
$users = json_decode($raw === false ? '' : $raw, true);
if (!is_array($users)) $users = [];

if ($method === 'POST' && $action === 'register') {
    $body = json_decode(file_get_contents('php://input') ?: '', true);
    $user = strtolower(trim((string)($body['username'] ?? '')));
    $hash = (string)($body['hash'] ?? '');
    if (!valid_user($user) || !valid_hash($hash)) fail_sync(400, 'Invalid credentials');
    if (isset($users[$user])) fail_sync(409, 'Username already taken');
    $users[$user] = ['hash' => $hash, 'created_at' => time()];
    rewind($usersHandle);
    ftruncate($usersHandle, 0);
    fwrite($usersHandle, json_encode($users, JSON_PRETTY_PRINT));
    fflush($usersHandle);
    flock($usersHandle, LOCK_UN);
    fclose($usersHandle);
    header('Content-Type: application/json');
    echo json_encode(['success' => true, 'username' => $user]);
    exit;
}

$auth = explode(':', $_SERVER['HTTP_X_AUTH'] ?? '', 2);
$user = strtolower(trim($auth[0] ?? ''));
$hash = $auth[1] ?? '';
if (!valid_user($user) || !valid_hash($hash) || !isset($users[$user]) ||
    !hash_equals($users[$user]['hash'], $hash)) fail_sync(401, 'Invalid credentials');
flock($usersHandle, LOCK_UN);
fclose($usersHandle);

$dir = $root . '/' . $user;
if (!is_dir($dir) && !mkdir($dir, 0700, true)) fail_sync(500, 'Storage unavailable');
$path = $dir . '/specter-sync.zip';

if ($method === 'GET' && $action === '') {
    if (!is_file($path)) fail_sync(404, 'No snapshot uploaded');
    header('Content-Type: application/octet-stream');
    header('Content-Length: ' . filesize($path));
    header('Cache-Control: no-store');
    readfile($path);
    exit;
}

if ($method === 'POST' && $action === '') {
    $length = (int)($_SERVER['CONTENT_LENGTH'] ?? 0);
    if ($length <= 0 || $length > $maxBytes) fail_sync(413, 'Upload size invalid');
    $tmp = $path . '.' . bin2hex(random_bytes(8)) . '.tmp';
    $source = fopen('php://input', 'rb');
    $target = fopen($tmp, 'xb');
    if (!$source || !$target) fail_sync(500, 'Upload unavailable');
    $written = 0;
    while (!feof($source)) {
        $chunk = fread($source, 65536);
        if ($chunk === false) break;
        $written += strlen($chunk);
        if ($written > $maxBytes) {
            fclose($source); fclose($target); unlink($tmp);
            fail_sync(413, 'Upload too large');
        }
        if (fwrite($target, $chunk) !== strlen($chunk)) {
            fclose($source); fclose($target); unlink($tmp);
            fail_sync(500, 'Upload failed');
        }
    }
    fclose($source);
    fflush($target);
    fclose($target);
    if ($written === 0) { unlink($tmp); fail_sync(400, 'Empty upload'); }
    if (!rename($tmp, $path)) { unlink($tmp); fail_sync(500, 'Install failed'); }
    header('Content-Type: application/json');
    echo json_encode(['success' => true, 'size' => $written]);
    exit;
}

fail_sync(405, 'Method not allowed');
