"""aim.py LOG [ID] -> mouse dx dy, distance, dyaw, dpitch to a watched bird ([HB.E1d.6] aim line).
Calibration: 16 mouse units per degree, positive pitch = up. Without ID prints yaw pitch birds."""
import math, re, sys
line = [l for l in open(sys.argv[1], errors='ignore') if 'aim eye=' in l][-1]
v = lambda s: tuple(map(float, s.strip('()').split(',')))
eye = v(re.search(r'eye=(\([^)]*\))', line).group(1))
yaw = float(re.search(r'yaw=(-?[\d.]+)', line).group(1)); pitch = float(re.search(r'pitch=(-?[\d.]+)', line).group(1))
birds = {int(i): v(p) for i, p in re.findall(r'(\d+)@(\([^)]*\))', line)}
if len(sys.argv) < 3: print(yaw, pitch, birds); sys.exit()
t = birds[int(sys.argv[2])]
dx, dy, dz = t[0]-eye[0], t[1]-eye[1], t[2]-eye[2]
dyaw = (math.degrees(math.atan2(dx, dz)) - yaw + 180) % 360 - 180
dpitch = math.degrees(math.atan2(dy, math.hypot(dx, dz))) - pitch
print(round(dyaw*16), round(-dpitch*16), round(math.dist(eye, t), 1), round(dyaw, 1), round(dpitch, 1))
