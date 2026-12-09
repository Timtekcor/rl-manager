"""Lecture / écriture Radiance RGBE (.hdr) avec RLE, en numpy."""
import numpy as np

def lire(chemin):
    with open(chemin, 'rb') as f: data = f.read()
    i = 0
    while True:
        j = data.index(b'\n', i); ligne = data[i:j]; i = j + 1
        if ligne.startswith(b'-Y') or ligne.startswith(b'+Y'):
            p = ligne.split(); H = int(p[1]); W = int(p[3]); break
    img = np.zeros((H, W, 4), np.uint8)
    buf = np.frombuffer(data, np.uint8)
    for y in range(H):
        if buf[i] == 2 and buf[i+1] == 2 and (int(buf[i+2]) << 8 | int(buf[i+3])) == W:
            i += 4
            for c in range(4):
                x = 0
                while x < W:
                    n = int(buf[i]); i += 1
                    if n > 128:
                        n -= 128; img[y, x:x+n, c] = buf[i]; i += 1
                    else:
                        img[y, x:x+n, c] = buf[i:i+n]; i += n
                    x += n
        else:
            img[y] = buf[i:i+W*4].reshape(W, 4); i += W*4
    e = img[..., 3].astype(np.float32)
    f = np.where(img[..., 3] > 0, np.ldexp(1.0, (e - 136).astype(np.int32)), 0).astype(np.float32)
    return img[..., :3].astype(np.float32) * f[..., None]

def ecrire(chemin, rgb):
    H, W, _ = rgb.shape
    m = rgb.max(axis=2)
    mant, ex = np.frexp(m)
    sc = np.where(m > 1e-32, mant * 256.0 / np.maximum(m, 1e-32), 0)
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = np.clip(rgb * sc[..., None], 0, 255).astype(np.uint8)
    out[..., 3] = np.where(m > 1e-32, ex + 128, 0).astype(np.uint8)
    res = bytearray(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n' + f'-Y {H} +X {W}\n'.encode())
    for y in range(H):
        res += bytes([2, 2, W >> 8, W & 255])
        for c in range(4):
            ligne = out[y, :, c]; x = 0
            while x < W:
                # suite de valeurs égales ?
                r = 1
                while x + r < W and r < 127 and ligne[x + r] == ligne[x]: r += 1
                if r >= 3:
                    res += bytes([128 + r, ligne[x]]); x += r
                else:
                    d = x; 
                    while d < W and d - x < 128:
                        if d + 2 < W and ligne[d] == ligne[d+1] == ligne[d+2]: break
                        d += 1
                    n = d - x
                    res += bytes([n]) + ligne[x:d].tobytes(); x = d
    with open(chemin, 'wb') as f: f.write(res)
