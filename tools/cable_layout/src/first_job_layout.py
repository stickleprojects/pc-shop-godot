"""Writes tests/Core/Cables/first_job_layout.json: the first job's machine as the shipped models place it, for the core cable tests (change 0038).

The boxes of every mesh of every fitted part (the case's own meshes give the inside of the case, shrunk by CableSpace.WallMargin and with
CableSpace.RoomAboveWalls above), and each connector's point and the way its plug points (the empty's Y axis), all in the case's frame, as
CableSpace takes them from the scene: a part stands at its slot point with the slot point's own transform (MachineAssembly). Run it again
when a model of the first job changes:

    python3 tools/cable_layout/src/first_job_layout.py tests/Core/Cables/first_job_layout.json
"""

from __future__ import annotations

import json
import struct
import sys
from pathlib import Path

import numpy as np

REPO = Path(__file__).resolve().parents[3]
PARTS = REPO / "src" / "Game" / "assets" / "parts"
JOB = REPO / "src" / "Game" / "data" / "first_job.json"

WALL_MARGIN = 0.012  # CableSpace.WallMargin
ROOM_ABOVE_WALLS = 0.06  # CableSpace.RoomAboveWalls
GLB_HEADER = 12  # the glb file header; the JSON chunk's length and type follow it
CHUNK_HEADER = 8


def load(part_id: str) -> dict:
    data = (PARTS / part_id / "model.glb").read_bytes()
    (length,) = struct.unpack("<I", data[GLB_HEADER : GLB_HEADER + 4])
    start = GLB_HEADER + CHUNK_HEADER
    return json.loads(data[start : start + length])


def local_matrix(node: dict) -> np.ndarray:
    if "matrix" in node:
        return np.array(node["matrix"]).reshape(4, 4).T
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    rotation = np.array(
        [
            [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
            [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
            [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
        ]
    )
    matrix = np.eye(4)
    matrix[:3, :3] = rotation * np.array(node.get("scale", [1, 1, 1]))
    matrix[:3, 3] = node.get("translation", [0, 0, 0])
    return matrix


def world_nodes(
    gltf: dict, base: np.ndarray
) -> dict[str, list[tuple[np.ndarray, dict]]]:
    found: dict[str, list[tuple[np.ndarray, dict]]] = {}

    def visit(index: int, parent: np.ndarray) -> None:
        node = gltf["nodes"][index]
        world = parent @ local_matrix(node)
        found.setdefault(node["name"], []).append((world, node))
        for child in node.get("children", []):
            visit(child, world)

    for index in gltf["scenes"][gltf.get("scene", 0)]["nodes"]:
        visit(index, base)
    return found


def mesh_boxes(gltf: dict, nodes: dict) -> list[tuple[list[float], list[float]]]:
    boxes = []
    for placed in nodes.values():
        for world, node in placed:
            if "mesh" not in node:
                continue
            # one box for the whole mesh, all its surfaces, as Godot's MeshInstance3D.GetAabb gives it
            accessors = [
                gltf["accessors"][primitive["attributes"]["POSITION"]]
                for primitive in gltf["meshes"][node["mesh"]]["primitives"]
            ]
            low = np.min([accessor["min"] for accessor in accessors], 0)
            high = np.max([accessor["max"] for accessor in accessors], 0)
            corners = np.array(
                [
                    [x, y, z, 1]
                    for x in (low[0], high[0])
                    for y in (low[1], high[1])
                    for z in (low[2], high[2])
                ]
            )
            moved = (world @ corners.T).T[:, :3]
            boxes.append((moved.min(0).tolist(), moved.max(0).tolist()))
    return boxes


def main(out: str) -> None:
    build = json.loads(JOB.read_text())["machine"]["build"]
    parts: list[dict] = []
    connectors: dict[str, dict] = {}

    def place(fitted: dict, base: np.ndarray) -> tuple[dict, dict]:
        part_id = fitted["part"]
        gltf = load(part_id)
        nodes = world_nodes(gltf, base)
        if fitted is not build:
            parts.extend(
                {
                    "part": part_id,
                    "position": low,
                    "size": (np.array(high) - np.array(low)).tolist(),
                }
                for low, high in mesh_boxes(gltf, nodes)
            )
        for spec in json.loads((PARTS / part_id / "part.json").read_text()).get(
            "connectors", []
        ):
            world, _ = nodes[spec["point"]][0]
            normal = world[:3, 1] / np.linalg.norm(world[:3, 1])
            connectors[f"{part_id}/{spec['id']}"] = {
                "point": world[:3, 3].tolist(),
                "normal": normal.tolist(),
                "kind": spec["kind"],
            }
        for slot, child in fitted.get("slots", {}).items():
            slot_world, _ = nodes[slot][0]
            place(child, slot_world)
        return gltf, nodes

    case_gltf, case_nodes = place(build, np.eye(4))
    case_boxes = mesh_boxes(case_gltf, case_nodes)
    low = np.min([box[0] for box in case_boxes], 0) + WALL_MARGIN
    high = np.max([box[1] for box in case_boxes], 0) - WALL_MARGIN
    high[1] += ROOM_ABOVE_WALLS
    layout = {
        "bounds": {"position": low.tolist(), "size": (high - low).tolist()},
        "parts": parts,
        "connectors": connectors,
    }
    Path(out).write_text(json.dumps(layout, indent=1) + "\n")


if __name__ == "__main__":
    main(sys.argv[1])
