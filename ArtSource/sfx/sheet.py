"""Contact sheets: waveform over a log-frequency spectrogram, many sounds on one page.  sheet.py out.png title file..."""
import sys, os, numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import lib as L; from scipy import signal as sg
def draw(ax, x, name, span=None):
    n = 1024; pad = np.concatenate([np.zeros(n // 2), x, np.zeros(n)]); f, t, Z = sg.stft(pad, L.SR, nperseg=n, noverlap=n * 7 // 8, nfft=4096, boundary=None); S = 20 * np.log10(np.abs(Z) + 1e-9); top = S.max()
    F = np.geomspace(40, 20000, 160); S = np.array([S[max(0, min(len(f) - 1, int(round(q / f[1]))))] for q in F]); T = t[-1]; ax.imshow(S, origin='lower', aspect='auto', extent=[0, T, 0, 1], cmap='magma', vmin=top - 75, vmax=top)
    w = x[::max(1, len(x) // 1500)] / (np.abs(x).max() + 1e-9); ax.plot(np.linspace(0, len(x) / L.SR, len(w)), 1.17 + w * .14, lw=.4, color='#8ec7ff')
    for q in (100, 1000, 10000): ax.axhline(np.log(q / 40) / np.log(500), color='w', lw=.25, alpha=.5)
    ax.set_xlim(0, max(T, span or 0)); ax.set_ylim(0, 1.33); ax.set_yticks([]); ax.set_facecolor('black'); ax.tick_params(labelsize=5, length=1.5, pad=1); m = L.measure(x)
    ax.set_title(f"{name}  {m['dur']:.2f}s c{m['cen']:.0f} L{m['loud']:.0f} f{m['flat']:.2f}", fontsize=6, pad=2)
def sheet(out, items, cols=8, title='', w=2.3, h=1.65, span=None):
    r = -(-len(items) // cols); fig, A = plt.subplots(r, cols, figsize=(cols * w, r * h), squeeze=False)
    for a in A.flat: a.axis('off')
    for a, (n, x) in zip(A.flat, items): a.axis('on'); draw(a, x, n, span)
    fig.suptitle(title, fontsize=8, y=.999); fig.tight_layout(pad=.4); fig.savefig(out, dpi=105); plt.close(fig)
if __name__ == '__main__':
    it = [(os.path.basename(p)[:24], L._read(p)) for p in sys.argv[3:]]; sheet(sys.argv[1], it, title=sys.argv[2])
