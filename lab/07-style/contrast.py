"""WCAG contrast of the Night chart colours. Run: python3 contrast.py"""
def lin(c):
    c /= 255
    return c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
def lum(h):
    h = h.lstrip('#'); r, g, b = (int(h[i:i + 2], 16) for i in (0, 2, 4))
    return 0.2126 * lin(r) + 0.7152 * lin(g) + 0.0722 * lin(b)
def contrast(a, b):
    la, lb = sorted((lum(a), lum(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)
surfaces = {'ground': '#0f1626', 'panel': '#141d33', 'raised': '#1a2642', 'pressed': '#22304f'}
colours = {
    'text': '#f0efec', 'text-2': '#c3c2b7', 'text-3': '#9299ab', 'line': '#27324d', 'line-strong': '#7380a2',
    'blue': '#3987e5', 'orange': '#d95926', 'aqua': '#199e70', 'yellow': '#c98500', 'magenta': '#d55181',
    'green': '#008300', 'violet': '#9085e9', 'red': '#e66767',
    'good': '#0ca30c', 'warning': '#fab219', 'serious': '#ec835a', 'critical': '#d03b3b',
}
print(f"{'':12s}" + ''.join(f'{s:>9s}' for s in surfaces))
for name, value in colours.items():
    print(f'{name:12s}' + ''.join(f'{contrast(value, s):9.2f}' for s in surfaces.values()))
print('surface steps against ground:', {k: round(contrast(v, surfaces['ground']), 2) for k, v in surfaces.items()})
