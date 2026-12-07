// ZIP (.vsix) を読む。外部のライブラリは使わず、Node.js の zlib だけで展開する。
'use strict';

const zlib = require('zlib');

const EOCD = 0x06054b50;      // 中央ディレクトリの終わり
const CENTRAL = 0x02014b50;   // 中央ディレクトリの 1 項目
const LOCAL = 0x04034b50;     // 各ファイルの先頭
const MAX_ENTRIES = 10000;
const MAX_UNCOMPRESSED = 50 * 1024 * 1024;

/** ZIP の中のファイル一覧を返す。壊れた ZIP なら例外を投げる。 */
function listEntries(buffer) {
    // 終わりの印は、最後の 22 バイトから (コメントがあれば最大 64 KB) 手前を探す
    const min = Math.max(0, buffer.length - 22 - 0xffff);
    let eocd = -1;
    for (let i = buffer.length - 22; i >= min; i--) {
        if (buffer.readUInt32LE(i) === EOCD) {
            eocd = i;
            break;
        }
    }
    if (eocd < 0) {
        throw new Error('ZIP 形式ではありません (終わりの印が見つかりません)。');
    }

    const count = buffer.readUInt16LE(eocd + 10);
    const start = buffer.readUInt32LE(eocd + 16);
    if (count === 0xffff || start === 0xffffffff) {
        throw new Error('ZIP64 形式には対応していません。');
    }
    if (count > MAX_ENTRIES) {
        throw new Error(`ファイルが多すぎます (${count} 件)。`);
    }

    const entries = [];
    let p = start;
    for (let n = 0; n < count; n++) {
        if (p + 46 > buffer.length || buffer.readUInt32LE(p) !== CENTRAL) {
            throw new Error('ZIP の一覧が壊れています。');
        }
        const flags = buffer.readUInt16LE(p + 8);
        const method = buffer.readUInt16LE(p + 10);
        const compressedSize = buffer.readUInt32LE(p + 20);
        const size = buffer.readUInt32LE(p + 24);
        const nameLength = buffer.readUInt16LE(p + 28);
        const extraLength = buffer.readUInt16LE(p + 30);
        const commentLength = buffer.readUInt16LE(p + 32);
        const localOffset = buffer.readUInt32LE(p + 42);
        const rawName = buffer.subarray(p + 46, p + 46 + nameLength);
        // ビット 11 が立っていれば UTF-8、そうでなくても ASCII の範囲なら同じ
        const name = rawName.toString((flags & 0x800) || rawName.every(b => b < 0x80) ? 'utf8' : 'latin1');
        entries.push({ name, method, compressedSize, size, localOffset, encrypted: (flags & 1) !== 0, isDirectory: name.endsWith('/') });
        p += 46 + nameLength + extraLength + commentLength;
    }

    return entries;
}

/** 1 ファイル分を展開して Buffer で返す。 */
function readEntry(buffer, entry) {
    if (entry.encrypted) {
        throw new Error('暗号化されたファイルは開けません。');
    }
    if (entry.size > MAX_UNCOMPRESSED) {
        throw new Error('ファイルが大きすぎます。');
    }
    const p = entry.localOffset;
    if (p + 30 > buffer.length || buffer.readUInt32LE(p) !== LOCAL) {
        throw new Error('ファイルの先頭が壊れています。');
    }
    const dataStart = p + 30 + buffer.readUInt16LE(p + 26) + buffer.readUInt16LE(p + 28);
    const data = buffer.subarray(dataStart, dataStart + entry.compressedSize);
    switch (entry.method) {
        case 0:
            return Buffer.from(data);
        case 8:
            return zlib.inflateRawSync(data, { maxOutputLength: MAX_UNCOMPRESSED });
        default:
            throw new Error(`この圧縮方式 (${entry.method}) には対応していません。`);
    }
}

/** 文字として読めるか (NUL を含まず、UTF-8 として正しい) を返す。 */
function isText(data) {
    if (data.includes(0)) {
        return false;
    }
    try {
        new TextDecoder('utf-8', { fatal: true }).decode(data);
        return true;
    } catch {
        return false;
    }
}

module.exports = { listEntries, readEntry, isText };
