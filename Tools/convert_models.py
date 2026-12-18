"""
Konwersja modeli 3D (GLB / OBJ) do prostego formatu JSON czytanego w Unity.

Unity bez dodatkowych pakietów nie importuje plików .glb, a materiały z .obj
w rendererze 2D URP nie mają oświetlenia. Dlatego modele są zapisywane jako
JSON (pozycje, normalne, UV, submeshe + kolor materiału) i budowane w runtime
przez MeshLibrary.cs, a cieniowanie robi własny shader FlappyBird/Stylized3D.

Uruchomienie (z katalogu repozytorium):
    python Tools/convert_models.py
"""

import json
import os
import struct
import sys

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Assets", "Resources", "FlappyArt")
OUT = os.path.join(ART, "Meshes")

COMPONENT = {5120: "b", 5121: "B", 5122: "h", 5123: "H", 5125: "I", 5126: "f"}
COUNT = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def read_accessor(gltf, binary, index):
    acc = gltf["accessors"][index]
    view = gltf["bufferViews"][acc["bufferView"]]
    fmt = COMPONENT[acc["componentType"]]
    n = COUNT[acc["type"]]
    size = struct.calcsize(fmt)
    stride = view.get("byteStride", size * n)
    start = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
    out = np.empty((acc["count"], n), dtype=np.float64)
    for i in range(acc["count"]):
        off = start + i * stride
        out[i] = struct.unpack_from("<" + fmt * n, binary, off)
    return out


def trs_matrix(node):
    if "matrix" in node:
        return np.array(node["matrix"], dtype=np.float64).reshape(4, 4).T
    t = np.array(node.get("translation", [0, 0, 0]), dtype=np.float64)
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    s = np.array(node.get("scale", [1, 1, 1]), dtype=np.float64)
    r = np.array([
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ])
    m = np.eye(4)
    m[:3, :3] = r * s
    m[:3, 3] = t
    return m


class Builder:
    """Zbiera wierzchołki i submeshe; konwertuje układ prawoskrętny -> Unity (odbicie X)."""

    def __init__(self, name):
        self.name = name
        self.pos, self.nrm, self.uv = [], [], []
        self.submeshes = {}

    def add(self, material, color, positions, normals, uvs, triangles, texture=""):
        base = len(self.pos)
        for p, n, t in zip(positions, normals, uvs):
            self.pos.append((-float(p[0]), float(p[1]), float(p[2])))
            self.nrm.append((-float(n[0]), float(n[1]), float(n[2])))
            self.uv.append((float(t[0]), float(t[1])))
        sub = self.submeshes.setdefault(material, {"material": material, "color": color, "texture": texture, "indices": []})
        for a, b, c in triangles:
            # odbicie osi zmienia kierunek nawinięcia trójkątów
            sub["indices"].extend((int(base + a), int(base + c), int(base + b)))

    def reorient(self, basis):
        """Obraca model macierzą 3x3 (wiersze = nowe osie X, Y, Z) i centruje go w (0, 0, 0)."""
        r = np.array(basis, dtype=np.float64)
        pos = np.array(self.pos) @ r.T
        pos -= (pos.min(0) + pos.max(0)) / 2
        nrm = np.array(self.nrm) @ r.T
        self.pos = [tuple(map(float, p)) for p in pos]
        self.nrm = [tuple(map(float, n)) for n in nrm]

    def save(self):
        data = {
            "name": self.name,
            "positions": [round(v, 5) for p in self.pos for v in p],
            "normals": [round(v, 4) for n in self.nrm for v in n],
            "uvs": [round(v, 5) for t in self.uv for v in t],
            "submeshes": [
                {
                    "material": s["material"],
                    "color": [round(float(c), 4) for c in s["color"]],
                    "texture": s["texture"],
                    "indices": s["indices"],
                }
                for s in self.submeshes.values()
            ],
        }
        path = os.path.join(OUT, self.name + ".json")
        with open(path, "w", encoding="utf-8") as f:
            json.dump(data, f, separators=(",", ":"))
        print(f"{self.name}: {len(self.pos)} wierzch., {len(self.submeshes)} submesh -> {os.path.relpath(path, ROOT)}")


def resource_path(abs_path):
    """Ścieżka dla Resources.Load (względem Assets/Resources, bez rozszerzenia)."""
    rel = os.path.relpath(abs_path, os.path.join(ROOT, "Assets", "Resources"))
    return os.path.splitext(rel)[0].replace(os.sep, "/")


def texture_for(gltf, binary, glb_path, name, tex_index):
    """Zwraca ścieżkę Resources tekstury; tekstury osadzone w GLB zapisuje jako PNG."""
    image = gltf["images"][gltf["textures"][tex_index]["source"]]
    if "uri" in image:
        return resource_path(os.path.join(os.path.dirname(glb_path), image["uri"]))
    view = gltf["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    folder = os.path.join(OUT, "Textures")
    os.makedirs(folder, exist_ok=True)
    out = os.path.join(folder, name + ".png")
    with open(out, "wb") as f:
        f.write(binary[start:start + view["byteLength"]])
    return resource_path(out)


def convert_glb(path, name=None, basis=None):
    data = open(path, "rb").read()
    json_len = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + json_len])
    bin_off = 20 + json_len
    bin_len = struct.unpack_from("<I", data, bin_off)[0]
    binary = data[bin_off + 8: bin_off + 8 + bin_len]

    name = name or os.path.splitext(os.path.basename(path))[0]
    builder = Builder(name)

    def visit(node_index, parent):
        node = gltf["nodes"][node_index]
        world = parent @ trs_matrix(node)
        if "mesh" in node:
            normal_m = np.linalg.inv(world[:3, :3]).T
            for prim in gltf["meshes"][node["mesh"]]["primitives"]:
                attrs = prim["attributes"]
                pos = read_accessor(gltf, binary, attrs["POSITION"])
                pos = (world[:3, :3] @ pos.T).T + world[:3, 3]
                nrm = read_accessor(gltf, binary, attrs["NORMAL"]) if "NORMAL" in attrs else np.zeros_like(pos)
                nrm = (normal_m @ nrm.T).T
                lens = np.linalg.norm(nrm, axis=1, keepdims=True)
                nrm = nrm / np.where(lens == 0, 1, lens)
                uv = read_accessor(gltf, binary, attrs["TEXCOORD_0"]) if "TEXCOORD_0" in attrs else np.zeros((len(pos), 2))
                uv[:, 1] = 1.0 - uv[:, 1]  # glTF: początek UV w lewym górnym rogu
                idx = read_accessor(gltf, binary, prim["indices"]).astype(int).reshape(-1, 3)

                mat = gltf["materials"][prim.get("material", 0)] if "materials" in gltf else {}
                pbr = mat.get("pbrMetallicRoughness", {})
                mat_name = mat.get("name", "default")
                color = pbr.get("baseColorFactor", [1, 1, 1, 1])
                texture = ""
                if "baseColorTexture" in pbr:
                    texture = texture_for(gltf, binary, path, name, pbr["baseColorTexture"]["index"])
                builder.add(mat_name, color, pos, nrm, uv, idx, texture)
        for child in node.get("children", []):
            visit(child, world)

    scene = gltf["scenes"][gltf.get("scene", 0)]
    for root in scene["nodes"]:
        visit(root, np.eye(4))
    if basis is not None:
        builder.reorient(basis)
    builder.save()


def convert_obj(path, name, colors):
    """OBJ z Blendera -> flat shading (każdy trójkąt ma własne wierzchołki)."""
    verts, faces, current = [], [], "default"
    for line in open(path, encoding="utf-8"):
        parts = line.split()
        if not parts:
            continue
        if parts[0] == "v":
            verts.append(np.array(list(map(float, parts[1:4]))))
        elif parts[0] == "usemtl":
            current = parts[1]
        elif parts[0] == "f":
            ids = [int(p.split("/")[0]) - 1 for p in parts[1:]]
            for i in range(1, len(ids) - 1):
                faces.append((current, ids[0], ids[i], ids[i + 1]))

    builder = Builder(name)
    for mat, a, b, c in faces:
        pa, pb, pc = verts[a], verts[b], verts[c]
        n = np.cross(pb - pa, pc - pa)
        length = np.linalg.norm(n)
        n = n / length if length > 0 else np.array([0.0, 1.0, 0.0])
        builder.add(mat, colors.get(mat, [1, 1, 1, 1]), [pa, pb, pc], [n, n, n], [(0, 0)] * 3, [(0, 1, 2)])
    builder.save()


def main():
    os.makedirs(OUT, exist_ok=True)
    env = os.path.join(ART, "Environment")
    for file in sorted(os.listdir(env)):
        if file.endswith(".glb"):
            convert_glb(os.path.join(env, file))
    convert_glb(os.path.join(ART, "Pipes", "pipe.glb"))

    # Ptak (główny): "Bird" autorstwa Quaterniusa, CC0 — https://poly.pizza/m/gYYC0gYMnw
    # Orientacja docelowa jak w bird.obj: dziób +Z, góra +Y, skrzydła wzdłuż X.
    convert_glb(os.path.join(ART, "Bird", "bird_jay.glb"), "bird_jay", basis=[[0, 1, 0], [0, 0, -1], [-1, 0, 0]])

    # Ptak zapasowy: Material.002 = korpus, Material.006 = dziób (przód modelu, oś +Z).
    convert_obj(
        os.path.join(ART, "Bird", "bird.obj"),
        "bird",
        {"Material.002": [1.0, 0.78, 0.18, 1.0], "Material.006": [1.0, 0.45, 0.12, 1.0]},
    )


if __name__ == "__main__":
    sys.exit(main())
