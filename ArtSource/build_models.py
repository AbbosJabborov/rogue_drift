# Builds the player cars, garage set and extra props, and exports them to Assets/_Game/Models.
#   /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P ArtSource/build_models.py
# Everything is written in Unity local space (x right, y up, z forward, metres). Each model is split into one
# object per material, named after the material in Assets/_Game/Materials (M_<name>), because the game swaps
# whole renderers to the wreck material.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Game", "Models")
parts = {}


def up(p):
    return Vector((-p[0], -p[2], p[1]))


def solid(mat, verts, faces):
    parts.setdefault(mat, []).append(([Vector(v) for v in verts], faces))


def loft(mat, rings):
    """Skin a list of closed rings (same point count) and cap both ends."""
    n = len(rings[0])
    verts = [p for r in rings for p in r]
    faces = [list(range(n)), list(range((len(rings) - 1) * n, len(rings) * n))]
    for i in range(len(rings) - 1):
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            faces.append([a, b, b + n, a + n])
    solid(mat, verts, faces)


def hull(mat, secs):
    """Car body from sections (z, half width, y bottom, y shoulder, y top, half width at top)."""
    loft(mat, [[(-w * .92, y0, z), (-w, (y0 + ys) / 2, z), (-w, ys, z), (-wt, y1, z),
                (wt, y1, z), (w, ys, z), (w, (y0 + ys) / 2, z), (w * .92, y0, z)] for z, w, y0, ys, y1, wt in secs])


def box(mat, c, s, top=(1, 1), shift=0, rot=(0, 0, 0), bevel=0.0):
    """Box; top scales the upper face (x, z), shift slides it along z, bevel chamfers the vertical edges."""
    x, y, z = s[0] / 2, s[1] / 2, s[2] / 2

    def ring(yy, kx, kz, dz):
        if bevel:
            b = bevel
            pts = [(-x + b, -z), (x - b, -z), (x, -z + b), (x, z - b), (x - b, z), (-x + b, z), (-x, z - b), (-x, -z + b)]
        else:
            pts = [(-x, -z), (x, -z), (x, z), (-x, z)]
        return [(px * kx, yy, pz * kz + dz) for px, pz in pts]
    m = Matrix.Translation(Vector(c)) @ (Matrix.Rotation(math.radians(rot[1]), 4, 'Y') @ Matrix.Rotation(math.radians(rot[0]), 4, 'X') @ Matrix.Rotation(math.radians(rot[2]), 4, 'Z'))
    loft(mat, [[m @ Vector(p) for p in r] for r in (ring(-y, 1, 1, 0), ring(y, top[0], top[1], shift))])


def cyl(mat, c, r, h, axis='y', n=12, r2=None):
    r2 = r if r2 is None else r2
    rings = []
    for t, rr in ((-h / 2, r), (h / 2, r2)):
        ring = []
        for k in range(n):
            a = 2 * math.pi * (k + .5) / n
            u, v = math.cos(a) * rr, math.sin(a) * rr
            p = {'y': (u, t, v), 'x': (t, u, v), 'z': (u, v, t)}[axis]
            ring.append(tuple(p[i] + c[i] for i in range(3)))
        rings.append(ring)
    loft(mat, rings)


def ring(mat, c, r, tube, h, n=14):
    """Fat chamfered ring lying flat (a tyre)."""
    prof = [(r - tube, -h / 2), (r - tube * .3, -h / 2), (r, -h / 4), (r, h / 4), (r - tube * .3, h / 2), (r - tube, h / 2)]
    verts, faces, m = [], [], len(prof)
    for k in range(n):
        a = 2 * math.pi * k / n
        verts += [(c[0] + math.cos(a) * p, c[1] + q, c[2] + math.sin(a) * p) for p, q in prof]
    for k in range(n):
        for j in range(m):
            a, b = k * m + j, k * m + (j + 1) % m
            c2, d = ((k + 1) % n) * m + (j + 1) % m, ((k + 1) % n) * m + j
            faces.append([a, b, c2, d])
    solid(mat, verts, faces)


def wheels(x, zf, zr, rf=.42, rr=.42, wf=.32, wr=.32, rim="PlayerTrim"):
    for s in (-1, 1):
        for z, r, w in ((zf, rf, wf), (zr, rr, wr)):
            cyl("Tire", (s * x, r, z), r, w, 'x', 14)
            cyl(rim, (s * (x + w / 2), r, z), r * .62, .04, 'x', 10)
            cyl("Tire", (s * (x + w / 2 + .02), r, z), r * .2, .04, 'x', 8)
            for a in range(5):
                t = a * 2 * math.pi / 5
                box("Tire", (s * (x + w / 2 + .012), r + math.cos(t) * r * .44, z + math.sin(t) * r * .44), (.03, r * .16, r * .16), rot=(math.degrees(t), 0, 0))


def export(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for mat, chunks in parts.items():
        me = bpy.data.meshes.new(mat)
        bm = bmesh.new()
        for verts, faces in chunks:
            vs = [bm.verts.new(up(v)) for v in verts]
            fs = [bm.faces.new([vs[i] for i in f]) for f in faces]
            bmesh.ops.recalc_face_normals(bm, faces=fs)
        bm.to_mesh(me)
        bm.free()
        me.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
        bpy.context.scene.collection.objects.link(bpy.data.objects.new(mat, me))
    parts.clear()
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)


# ---------- cars ----------
def pocket():
    B = "Player"
    hull(B, [(-1.85, .88, .34, .8, .95, .8), (-1.6, .95, .26, .85, 1.0, .84), (.75, .95, .26, .82, .98, .82), (1.6, .92, .28, .72, .84, .74), (1.88, .8, .36, .62, .7, .64)])
    box("Glass", (0, 1.26, -.55), (1.66, .56, 2.3), (.84, .72), -.12)
    box(B, (0, 1.57, -.67), (1.42, .1, 1.72), (.94, .94))
    box(B, (0, 1.6, -1.62), (1.4, .07, .4), rot=(-10, 0, 0))
    for x in (-.24, .24):
        box("PlayerTrim", (x, 1.635, -.67), (.2, .03, 1.6))
        box("PlayerTrim", (x, .93, 1.12), (.2, .04, 1.1), rot=(9, 0, 0))
    for s in (-1, 1):
        for z in (1.18, -1.18):
            box(B, (s * .96, .74, z), (.18, .3, 1.05), (.7, .7))
        cyl("Headlight", (s * .56, .6, 1.84), .17, .12, 'z', 10)
        box("Taillight", (s * .72, .78, -1.86), (.22, .34, .08))
        box("Tire", (s * .94, 1.08, .32), (.26, .14, .16))
        cyl("PlayerTrim", (s * .3, .32, -1.9), .08, .16, 'z', 8)
    box("Tire", (0, .42, 1.86), (1.0, .2, .1))
    box("Tire", (0, .28, 1.84), (1.6, .1, .24))
    wheels(.88, 1.18, -1.18)


def brute():
    B, T = "Brute", "BruteStripe"
    hull(B, [(-2.25, .95, .42, .92, 1.04, .82), (-1.9, 1.06, .32, .96, 1.1, .92), (-.4, 1.06, .3, .92, 1.04, .9), (1.7, 1.03, .3, .88, .98, .86), (2.2, .98, .36, .82, .9, .84)])
    box("Glass", (0, 1.32, -.75), (1.74, .5, 2.2), (.8, .62), -.16)
    box(B, (0, 1.58, -.92), (1.36, .08, 1.36))
    box(T, (0, 1.14, 1.05), (.72, .24, 1.0), (.8, .8), -.08)
    box("Tire", (0, 1.15, 1.55), (.56, .14, .06))
    for x in (-.3, .3):
        box(T, (x, 1.635, -.92), (.24, .03, 1.36))
        box(T, (x, 1.07, -1.95), (.24, .04, .56), rot=(4, 0, 0))
        box(T, (x, 1.0, 1.72), (.24, .04, .9), rot=(5, 0, 0))
    box("Tire", (0, .66, 2.2), (1.7, .28, .1))
    box("Tire", (0, .36, 2.28), (2.0, .16, .22))
    box(B, (0, 1.16, -2.14), (1.8, .12, .34), rot=(-12, 0, 0))
    for s in (-1, 1):
        for x in (.7, .46):
            cyl("Headlight", (s * x, .67, 2.25), .11, .06, 'z', 10)
        box(B, (s * 1.08, .8, -1.38), (.26, .4, 1.3), (.6, .7))
        box(B, (s * 1.04, .76, 1.4), (.18, .32, 1.15), (.6, .7))
        box("Taillight", (s * .62, .8, -2.26), (.66, .16, .08))
        box("Tire", (s * 1.0, 1.1, .28), (.28, .14, .18))
        for z in (-.1, .25, .6):
            cyl("PlayerTrim", (s * 1.1, .32, z), .07, .3, 'z', 8)
    wheels(.98, 1.4, -1.38, .44, .5, .34, .46)


def drifter():
    B, G = "Drifter", "DrifterGlow"
    hull(B, [(-2.05, .84, .4, .78, .88, .74), (-1.7, .93, .28, .84, .94, .8), (-.3, .93, .24, .76, .88, .78), (1.4, .9, .24, .66, .76, .72), (2.05, .74, .32, .52, .58, .58)])
    box("Glass", (0, 1.08, -.5), (1.56, .46, 2.3), (.78, .5), -.14)
    box(B, (0, 1.32, -.64), (1.2, .07, 1.14))
    box("Tire", (0, .79, .95), (.7, .05, .6), rot=(4, 0, 0))
    for s in (-1, 1):
        box(B, (s * .92, .84, 1.32), (.4, .16, 1.1), (.8, .62))
        box(B, (s * .94, .9, -1.3), (.46, .2, 1.2), (.8, .62))
        box("Tire", (s * .6, 1.14, -1.82), (.08, .6, .22), rot=(-14, 0, 0))
        box("Tire", (s * 1.04, 1.44, -1.94), (.06, .28, .56))
        box("Headlight", (s * .46, .48, 2.05), (.4, .12, .08))
        box("Taillight", (s * .56, .7, -2.06), (.5, .12, .08))
        box("PlayerTrim", (s * .985, .5, .02), (.05, .1, 1.5))
        box(G, (s * .82, .17, .02), (.08, .06, 1.5))
        box("Tire", (s * .88, .96, .3), (.3, .12, .16))
    box("Tire", (0, 1.46, -1.96), (2.1, .07, .54), rot=(-8, 0, 0))
    box("PlayerTrim", (0, 1.5, -2.2), (2.1, .08, .06))
    box("Tire", (0, .26, 2.0), (1.8, .06, .42))
    box("Tire", (0, .36, -2.02), (1.4, .16, .2))
    box(G, (0, .17, -1.8), (1.3, .06, .08))
    cyl("PlayerTrim", (.5, .38, -2.12), .11, .3, 'z', 10)
    box("PlayerTrim", (0, 1.365, -.64), (.3, .03, 1.12))
    wheels(.92, 1.32, -1.3, .4, .42, .32, .38)


def dawnbreaker():
    B, G = "Dawnbreaker", "DawnbreakerGlow"
    hull(B, [(-2.15, .92, .44, .8, .9, .7), (-1.6, 1.04, .26, .84, .98, .78), (-.2, 1.0, .22, .66, .8, .74), (1.3, 1.0, .22, .56, .64, .74), (2.25, .82, .24, .36, .4, .62)])
    loft("Glass", [[(-.62, .62, 1.25), (.62, .62, 1.25), (.6, .63, 1.24), (-.6, .63, 1.24)],
                   [(-.76, .72, .2), (.76, .72, .2), (.5, 1.22, .1), (-.5, 1.22, .1)],
                   [(-.7, .86, -1.0), (.7, .86, -1.0), (.42, 1.24, -.75), (-.42, 1.24, -.75)],
                   [(-.36, .9, -1.9), (.36, .9, -1.9), (.3, .96, -1.9), (-.3, .96, -1.9)]])
    box("Tire", (0, 1.1, -1.2), (.2, .3, 1.3), (.5, .7), -.1)
    for s in (-1, 1):
        box("Tire", (s * 1.0, .56, -.42), (.12, .36, .9), (1, .6), -.14)
        box(B, (s * .97, .86, 1.36), (.4, .14, 1.1), (.8, .6), -.06)
        box(B, (s * .98, .96, -1.42), (.5, .16, 1.2), (.8, .62))
        box("Headlight", (s * .6, .46, 1.98), (.5, .06, .3), rot=(8, s * 20, 0))
        box("Tire", (s * .84, 1.16, -1.92), (.08, .46, .5), (1, .6), -.1)
        box(G, (s * .99, .28, .1), (.06, .06, 1.7))
        cyl("PlayerTrim", (s * .16, .56, -2.16), .11, .14, 'z', 8)
    box("Tire", (0, 1.4, -2.02), (2.04, .06, .46), rot=(-6, 0, 0))
    box(G, (0, 1.4, -2.26), (2.0, .05, .05))
    box("Taillight", (0, .76, -2.14), (1.6, .08, .08))
    box("Tire", (0, .2, 2.2), (1.7, .06, .34))
    box("Tire", (0, .34, -2.1), (1.6, .2, .24))
    wheels(.95, 1.36, -1.42, .42, .46, .32, .42, "DawnbreakerGlow")


# ---------- garage set: open roof and open rear, big doorway at +z ----------
def garage():
    W, D, HT, DW = 9.0, 8.0, 5.2, 4.2  # half width, half depth, wall height, half doorway
    box("Pavement", (0, .009, 0), (W * 2, .018, D * 2))
    for s in (-1, 1):
        box("GarageWall", (s * W, HT / 2, 0), (.4, HT, D * 2))
        box("GarageWall", (s * (W + DW) / 2, HT / 2, D), (W - DW, HT, .4))
        box("ConcreteDark", (s * W, HT + .1, 0), (.6, .2, D * 2 + .4))
        box("HazardStripe", (s * DW, 2.1, D - .02), (.34, 4.2, .5))
        box("GarageNeon", (s * (DW - .24), 2.05, D - .3), (.08, 4.0, .08))
        for z in (-5, -1.5, 2, 5.5):
            box("ConcreteDark", (s * (W - .3), HT / 2, z), (.24, HT, .4))
        box("HazardStripe", (s * (W - .24), 1.2, 0), (.08, .14, D * 2 - .4))
    box("GarageWall", (0, 4.75, D), (DW * 2, .9, .4))
    box("ConcreteDark", (0, HT + .1, D), (W * 2 + .6, .2, .6))
    for k in range(4):  # rolled-up shutter
        box("Concrete", (0, 4.2 + k * .06, D - .34 - k * .02), (DW * 2 - .5, .05, .16))
    box("GarageNeon", (0, 4.12, D - .3), (DW * 2 - .5, .08, .08))
    # turntable
    cyl("ConcreteDark", (0, .02, 0), 3.3, .04, 'y', 40)
    cyl("GarageNeon", (0, .03, 0), 3.12, .04, 'y', 40)
    cyl("Tire", (0, .04, 0), 3.02, .04, 'y', 40)
    for k in range(20):
        a = k * math.pi / 10
        box("HazardStripe", (math.cos(a) * 3.75, .035, math.sin(a) * 3.75), (.5, .02, .22), rot=(0, -math.degrees(a), 0))
    # right: tool chest, shelf, compressor
    for k in range(4):
        box("Chaser", (6.6, .5 + k * .42, 7.2), (2.6, .38, .9))
        box("PlayerTrim", (6.6, .58 + k * .42, 6.73), (1.6, .06, .06))
    box("Tire", (6.6, .2, 7.2), (2.7, .28, .8))
    box("ConcreteDark", (6.6, 2.0, 7.2), (2.7, .1, 1.0))
    box("ConcreteDark", (6.6, 3.4, 7.7), (3.0, 1.5, .1))
    for i, x in enumerate((-1.1, -.7, -.3, .2, .7, 1.1)):
        box(("PlayerTrim", "Interceptor", "Concrete")[i % 3], (6.6 + x, 3.35, 7.6), (.12, .6 + .25 * (i % 3), .08), rot=(0, 0, 8 * (-1) ** i))
    # left: tyre stacks, oil drums, crate
    for k in range(4):
        ring("Tire", (-6.4, .25 + k * .42, 6.9), .8, .42, .4)
    for k in range(3):
        ring("Tire", (-7.7, .25 + k * .42, 5.6), .8, .42, .4)
    ring("Tire", (-6.1, .6, 5.4), .8, .42, .4)
    for x, z, m in ((-7.6, 2.8, "Barrel"), (-7.4, 1.2, "Player")):
        cyl(m, (x, .85, z), .62, 1.6, 'y', 14)
        for y in (.4, .9, 1.4):
            cyl("BarrelBand", (x, y, z), .65, .08, 'y', 14)
    box("Crate", (7.6, .7, 3.6), (1.4, 1.3, 1.4), rot=(0, 12, 0))
    box("Crate", (7.5, 1.8, 3.6), (1.0, .9, 1.0), rot=(0, -14, 0))
    # wall art and strip lights
    for x in (-6.6,):
        box("PlayerTrim", (x, 3.1, 7.76), (2.4, 1.7, .06))
        for i in range(6):
            for j in range(4):
                if (i + j) % 2:
                    box("Tire", (x - 1.0 + i * .4, 2.5 + j * .4, 7.72), (.4, .4, .04))
    for s in (-1, 1):
        box("Headlight", (s * (W - .5), 4.5, 0), (.14, .14, 9))
        box("Headlight", (s * 6.6, 4.75, 7.6), (2.6, .12, .12))


# ---------- props ----------
def tirestack():
    for k, (x, z) in enumerate(((0, 0), (.08, -.05), (-.05, .06), (.03, .02))):
        ring("PlayerTrim" if k == 2 else "Tire", (x, .24 + k * .44, z), .85, .45, .42, 12)


def crates():
    for c, s, r in (((-.75, .7, 0), 1.4, 6), ((.85, .7, .15), 1.4, -9), ((0, 2.0, 0), 1.2, 18)):
        box("Crate", c, (s, s, s), rot=(0, r, 0))
        for y in (-.42, .42):
            box("CrateTrim", (c[0], c[1] + y * s, c[2]), (s + .1, .16, s + .1), rot=(0, r, 0))


def dumpster():
    box("Dumpster", (0, .95, 0), (3.4, 1.4, 1.7), (1.06, 1.16))
    box("Tire", (0, 1.72, -.35), (3.6, .1, 1.15), rot=(10, 0, 0))
    box("ConcreteDark", (0, 1.62, 0), (3.72, .12, 2.06))
    for s in (-1, 1):
        for z in (-.6, .6):
            cyl("Tire", (s * 1.4, .16, z), .16, .14, 'x', 8)
        box("ConcreteDark", (s * .9, .95, .92), (.14, 1.2, .1))
    box("HazardStripe", (0, .5, .84), (2.6, .16, .08))
    box("Tire", (-.8, 1.86, .4), (.8, .5, .6), (.7, .7), rot=(0, 20, 0))


def vending():
    box("Vending", (0, 1.35, 0), (1.6, 2.6, 1.1))
    box("VendingGlow", (-.2, 1.65, .57), (1.0, 1.6, .06))
    box("VendingGlow", (0, 2.78, .1), (1.5, .3, .9))
    for i in range(3):
        for j in range(3):
            box(("Player", "Chaser", "Interceptor")[(i + j) % 3], (-.52 + i * .32, 1.15 + j * .5, .62), (.18, .3, .06))
    box("Tire", (.55, 1.5, .57), (.26, .9, .06))
    box("Tire", (-.1, .45, .57), (1.0, .3, .06))


def container():
    """Solid shipping container, 12 x 3.2 x 4."""
    box("Container", (0, 1.6, 0), (12, 3.0, 3.9))
    for i in range(16):
        x = -5.6 + i * .747
        for s in (-1, 1):
            box("Container", (x, 1.6, s * 2.0), (.36, 2.6, .16))
        box("Container", (x, 3.14, 0), (.36, .12, 3.5))
    for x in (-5.95, 5.95):
        for z in (-1.95, 1.95):
            box("ContainerTrim", (x, 1.6, z), (.26, 3.2, .26))
        for y in (.1, 3.1):
            box("ContainerTrim", (x, y, 0), (.26, .24, 4.0))
        for z in (-.9, -.35, .35, .9):
            cyl("PlayerTrim", (x * 1.02, 1.6, z), .06, 2.7, 'y', 6)
    for z in (-1.95, 1.95):
        for y in (.1, 3.1):
            box("ContainerTrim", (0, y, z), (12, .24, .26))
    box("PlayerTrim", (-2.6, 2.0, 2.1), (3.2, .5, .06))
    box("PlayerTrim", (2.6, 2.0, -2.1), (3.2, .5, .06))


def arrowsign():
    """Lit chevron board."""
    for s in (-1, 1):
        cyl("ConcreteDark", (s * 1.5, 1.1, 0), .09, 2.2, 'y', 6)
        box("ConcreteDark", (s * 1.5, .06, 0), (.3, .12, 1.3))
    box("Tire", (0, 1.9, 0), (4.2, 1.5, .2))
    for i in range(3):
        for s in (-1, 1):
            box("SignGlow", (-1.2 + i * 1.2, 1.9 + s * .27, .13), (.8, .2, .06), rot=(0, 0, -s * 45))
            box("SignGlow", (-1.2 + i * 1.2, 1.9 + s * .27, -.13), (.8, .2, .06), rot=(0, 0, -s * 45))


def cart():
    for y, k in ((.62, .8), (.82, .9), (1.02, 1.0)):
        for s in (-1, 1):
            box("PlayerTrim", (s * .42 * k, y, 0), (.05, .05, 1.3 * k))
            box("PlayerTrim", (0, y, s * .65 * k), (.84 * k, .05, .05))
    for i in range(5):
        for s in (-1, 1):
            box("PlayerTrim", (s * .38, .8, -.5 + i * .25), (.04, .46, .04))
    box("PlayerTrim", (0, .56, 0), (.66, .05, 1.0))
    box("Chaser", (0, 1.12, -.8), (.9, .1, .1))
    box("PlayerTrim", (0, .3, 0), (.56, .05, 1.0))
    for s in (-1, 1):
        for z in (-.45, .45):
            box("PlayerTrim", (s * .3, .4, z), (.05, .5, .05))
            cyl("Tire", (s * .3, .11, z), .11, .08, 'x', 8)


def planter():
    box("Concrete", (0, .45, 0), (2.6, .9, 2.6), (1.08, 1.08), bevel=.25)
    box("Crate", (0, .92, 0), (2.3, .1, 2.3), bevel=.25)
    cyl("CrateTrim", (0, 1.7, 0), .2, 1.8, 'y', 6, .14)
    for y, r, h in ((2.9, 1.5, 1.7), (4.0, 1.15, 1.5), (4.95, .75, 1.3)):
        cyl("Leaf", (0, y, 0), r, h, 'y', 7, r * .35)


os.makedirs(OUT, exist_ok=True)
for fn, name in ((pocket, "CarPocketRocket"), (brute, "CarBrute"), (drifter, "CarDrifter"), (dawnbreaker, "CarDawnbreaker"), (garage, "Garage"),
                 (tirestack, "TireStack"), (crates, "Crates"), (dumpster, "Dumpster"), (vending, "VendingMachine"), (container, "Container"),
                 (arrowsign, "ArrowSign"), (cart, "ShoppingCart"), (planter, "Planter")):
    fn()
    export(name)
    print("built", name)
