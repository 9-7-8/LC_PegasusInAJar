"""Run inside Blender, with no file open: poses the exported pegasus with its own clips, with all 8 saddlebags on, to see if they fit.
blender --background --factory-startup --disable-autoexec --python tools/bag_view.py -- OUT.png [clip:frame ...]
The places come from Riding/Cargo.cs (BagPlaces), and each bag follows the same bone as in the game."""
import bpy, sys, os, struct, re, math
import numpy as np
from mathutils import Vector, Matrix, Quaternion

out, *poses = sys.argv[sys.argv.index("--") + 1:]
poses = poses or ["idle:0", "gallop:8", "fly:0"]
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, "..", "src", "Pegasus")
SCALE = 1.45
code = open(os.path.join(SRC, "Riding", "Cargo.cs"), encoding="utf-8").read()
block = re.search(r"BagPlaces =\s*\{(.*?)\};", code, re.S).group(1)
places = [tuple(float(x) for x in re.findall(r"-?\d+(?:\.\d+)?(?=f)", line)) for line in re.findall(r"new BagPlace\(([^)]*)\)", block)]
tall = float(re.search(r"BagTall = ([\d.]+)f", code).group(1))
assert len(places) == 4 and all(len(p) == 5 for p in places), places

f = open(os.path.join(SRC, "Resources", "pegasus.bytes"), "rb")
rd = lambda fmt: struct.unpack("<" + fmt, f.read(struct.calcsize("<" + fmt)))
text = lambda: f.read(rd("B")[0]).decode()
assert f.read(4) == b"PEG1"
names, parents, bind = [], [], []
for _ in range(rd("i")[0]): names.append(text()); parents.append(rd("i")[0]); bind.append(np.array(rd("16f")).reshape(4, 4))
parts = {}
for _ in range(rd("i")[0]):
    label = text(); n = rd("i")[0]; v, b, w = [], [], []
    for _ in range(n): a = rd("8f"); v.append(a[:3]); b.append(rd("4B")); w.append(rd("4f"))
    k = rd("i")[0]; parts[label] = (np.array(v), np.array(b), np.array(w), rd(f"{k}i"))
clips = {}
for _ in range(rd("i")[0]):
    name = text(); rd("f"); rd("B"); fr = rd("i")[0]
    clips[name] = np.frombuffer(f.read(fr * len(names) * 32), "<f4").reshape(fr, len(names), 8)


def posed(clip, frame):
    world = []
    for i, r in enumerate(clips[clip][frame % len(clips[clip])]):
        q = Quaternion((r[6], r[3], r[4], r[5]))
        m = np.array(Matrix.Translation(Vector(r[:3].tolist())) @ q.to_matrix().to_4x4() @ Matrix.Scale(float(r[7]), 4))
        world.append(m if parents[i] < 0 else world[parents[i]] @ m)
    return [a @ b for a, b in zip(world, bind)]


def main_bone(p):
    v, b, w, _ = parts["body"]
    # never a leg, so the bags don't swing with them
    main = b[np.arange(len(v)), np.argmax(w, 1)]
    ok = np.array([int(names[k].rsplit(".", 1)[-1]) < 19 if names[k].startswith("b:Bone.") else True for k in main])
    d = np.where(ok, ((v - p) ** 2).sum(1), 9e9)
    return int(main[int(np.argmin(d))])


with open(os.path.join(SRC, "Resources", "bag.bytes"), "rb") as g:
    gr = lambda fmt: struct.unpack("<" + fmt, g.read(struct.calcsize("<" + fmt)))
    assert g.read(4) == b"MSH1"; bag = []
    for _ in range(gr("i")[0]):
        g.read(gr("B")[0]); col = gr("4f"); n = gr("i")[0]
        vs = [gr("6f")[:3] for _ in range(n)]; k = gr("i")[0]; bag.append((col, np.array(vs), gr(f"{k}i")))

B = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]])   # Unity back to Blender
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
sc = bpy.context.scene


def mesh(name, v, t, col, dx):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(x) for x in (v @ B.T + np.array([dx, 0, 0]))], [], [(t[i], t[i + 2], t[i + 1]) for i in range(0, len(t), 3)])
    for p in me.polygons: p.use_smooth = True
    m = bpy.data.materials.new(name); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*col[:3], 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
    me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new(name, me))


COL = {"body": (0.42, 0.20, 0.10), "wings": (0.75, 0.72, 0.68), "eyes": (0.01, 0.01, 0.01)}
for n, pose in enumerate(poses):
    clip, _, frame = pose.partition(":"); mats = posed(clip, int(frame or 0)); dx = n * 3.2
    for label, (v, b, w, t) in parts.items():
        h = np.c_[v, np.ones(len(v))]
        pts = sum(np.einsum("nij,nj->ni", np.array(mats)[b[:, k]], h) * w[:, k:k + 1] for k in range(4))[:, :3] * SCALE
        mesh(label, pts, t, COL[label], dx)
    for side in (1, -1):
        for x, y, z, yaw, roll in places:
            # the same as the game: yaw turns it round (90 is flat against its side), then roll tips its top inwards
            rot = Matrix.Rotation(math.radians(roll * side), 4, "Z") @ Matrix.Rotation(math.radians(yaw * side), 4, "Y")
            rest = Matrix.Translation((x * side / SCALE, y / SCALE, z / SCALE)) @ rot @ Matrix.Scale(tall / SCALE, 4)
            m = mats[main_bone(np.array([x * side, y, z]) / SCALE)] @ np.array(rest)
            for col, vs, t in bag:
                mesh("bag", ((np.c_[vs - [0, 0.5, 0], np.ones(len(vs))] @ m.T)[:, :3]) * SCALE, t, col, dx)

sc.render.engine = "BLENDER_EEVEE_NEXT"; sc.render.resolution_x, sc.render.resolution_y = 620 * len(poses), 1500; sc.view_settings.view_transform = "Standard"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.36, 0.42, 0.40, 1)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sc.collection.objects.link(sun); sun.data.energy = 3; sun.rotation_euler = (0.7, 0.35, 0.8)
# each row is another view: from the side, from behind and from the front
import tempfile
rows = []
for view in (Vector((6, -2.2, 2.2)), Vector((2.6, 6, 3.6)), Vector((2.6, -6, 2.0))):
    cams = []
    for n in range(len(poses)):
        cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
        cam.data.type = "ORTHO"; cam.data.ortho_scale = 3.6
        target = Vector((n * 3.2, 0, 1.35)); cam.location = target + view; cam.rotation_euler = (-view).to_track_quat("-Z", "Y").to_euler()
        # hide the other poses, so they don't get in the way
        for o in sc.objects:
            if o.type == "MESH": o.hide_render = not (n * 3.2 - 0.01 <= sum(v[0] for v in (o.matrix_world @ Vector(c) for c in o.bound_box)) / 8 + 1.6 < (n + 1) * 3.2)
        sc.render.resolution_x, sc.render.resolution_y = 620, 500
        path = os.path.join(tempfile.gettempdir(), f"bagview{len(rows)}_{n}.png"); sc.render.filepath = path; bpy.ops.render.render(write_still=True); cams.append(path)
    rows.append(cams)
W, H = 620, 500
full = np.zeros((H * len(rows), W * len(poses), 4), np.float32)
for r, cams in enumerate(rows):
    for c, p in enumerate(cams):
        img = bpy.data.images.load(p); px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px)
        full[(len(rows) - 1 - r) * H:(len(rows) - r) * H, c * W:(c + 1) * W] = px.reshape(H, W, 4); os.remove(p)
img = bpy.data.images.new("all", W * len(poses), H * len(rows)); img.pixels.foreach_set(full.ravel()); img.filepath_raw = out; img.file_format = "PNG"; img.save()
print("=== saved", out)
