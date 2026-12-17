"""
生成登录背景人物 Back12 的 Spine 3.8 骨骼数据（Back12.json）。

输入：layers.json（各部件位置、轴心）和 images/ 下的部件 PNG（来自 Back_1_2 拆层）。
输出：Back12.json，可用 Spine 命令行导入成工程：
    Spine.com -i Back12.json -o Back12.spine -r Back12

内容：
- 静态部件（身体、腿、手臂、头……）用 region 附件，挂在各自骨骼上；
- 衣料部件（斗篷、围巾、细带、内外裙、挂饰、头发）用网格附件，按骨骼链自动分配权重，
  根部一段权重给父骨骼（固定不动），往末梢在相邻骨骼之间平滑过渡；
- wind 动画：每根链骨骼按相位延迟正弦摆动，所有频率都是循环时长的整数倍，首尾无缝。

坐标：layers.json 是人物画布像素（x 向右、y 向下）；Spine 里以脚底根点为原点、y 向上。
"""
import json
import math
import os

HERE = os.path.dirname(os.path.abspath(__file__))
LOOP = 4.0  # wind 动画时长（秒）
FPS = 30  # 关键帧采样率（末梢抖动频率较高，15 不够平滑）

# 骨骼链：关节点和末梢（人物画布像素，最后一个点是梢）、父骨骼、根部固定长度、风力参数
# amp: 第一根骨骼摆幅（度）；growth: 每往下一根乘以的系数；cycles: 一个循环内摆几次；
# lag: 相邻骨骼相位延迟（弧度）；offset: 整体相位（弧度）；gust: 阵风强弱幅度
# flutter / flutter_cycles: 叠加在末梢的小幅高频抖动（度、一个循环内次数），从第二根骨骼起逐根加强
# lift: 阵风变强时整条链额外抬起的角度（度，负数为逆着下垂方向抬起）
# segments: 把 points 折线按等弧长重新切成这么多根骨骼（骨骼越多，波浪沿布面传播越明显）
CHAINS = {
    # 斗篷是一整块布，右上角挂在肩上，两个自由角：左尖角、下垂角。
    # 上缘链通到左尖角，下摆链沿后背通到下垂角；两条链相位错开，布面才会起伏扭动，而不是整块硬板一起摆。
    "cape": dict(parent="torso", points=[(300, 104), (245, 122), (178, 160), (100, 184), (31, 232)], pin=30,
                 segments=6, amp=1.6, growth=1.28, cycles=3, lag=0.85, offset=0.0, gust=0.4,
                 flutter=1.6, flutter_cycles=8, lift=-4.0, pin_radial=True),
    "capeb": dict(parent="torso", points=[(302, 112), (292, 178), (240, 230), (170, 262), (121, 293)], pin=40,
                  segments=6, amp=1.3, growth=1.3, cycles=3, lag=0.9, offset=1.7, gust=0.4,
                  flutter=1.8, flutter_cycles=7, lift=-3.0, pin_radial=True),
    "scarf": dict(parent="hood", points=[(247, 114), (215, 120), (185, 124), (158, 128)], pin=6,
                  amp=5.0, growth=1.3, cycles=4, lag=0.9, offset=1.0, gust=0.35),
    "trim": dict(parent="hood", points=[(222, 119), (200, 104), (176, 90)], pin=4,
                 amp=7.0, growth=1.3, cycles=5, lag=1.0, offset=2.0, gust=0.35),
    "hem": dict(parent="torso", points=[(286, 174), (250, 212), (215, 245), (180, 272)], pin=14,
                amp=1.5, growth=1.4, cycles=2, lag=0.7, offset=0.6, gust=0.35),
    "skirt": dict(parent="torso", points=[(288, 170), (255, 205), (210, 245)], pin=14,
                  amp=1.2, growth=1.4, cycles=2, lag=0.7, offset=1.4, gust=0.35),
    "tassel": dict(parent="belt", points=[(319, 192), (335, 235), (350, 280)], pin=4,
                   amp=3.0, growth=1.2, cycles=3, lag=0.6, offset=2.5, gust=0.35),
    "hair": dict(parent="head", points=[(288, 70), (268, 58), (250, 48)], pin=16,
                 amp=2.0, growth=1.3, cycles=3, lag=0.6, offset=0.3, gust=0.35),
}


def resample(points, n):
    """把折线按等弧长切成 n 段，返回 n+1 个点"""
    lengths = [math.dist(points[k], points[k + 1]) for k in range(len(points) - 1)]
    total = sum(lengths)
    out = []
    for i in range(n + 1):
        target = total * i / n
        k = 0
        while k < len(lengths) - 1 and target > lengths[k]:
            target -= lengths[k]
            k += 1
        f = min(1.0, target / lengths[k]) if lengths[k] > 0 else 0.0
        a, b = points[k], points[k + 1]
        out.append((a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f))
    return out


for _chain in CHAINS.values():
    if "segments" in _chain:
        _chain["points"] = resample(_chain["points"], _chain["segments"])

# 网格部件用到的骨骼链（默认是和部件同名的那一条）；多条链时按顶点到各链的距离混合权重
MESH_CHAINS = {"cape": ["cape", "capeb"], "cords": ["hem"]}

# 静态骨骼的父子关系（layers.json 里的 parent 有些指向衣料，这里按身体结构重新指定）
STATIC_PARENT = {
    "leg_l": "root", "leg_r": "root", "torso": "root",
    "arm_l": "torso", "belt": "torso", "arm": "torso", "forearm": "arm", "hand": "forearm",
    "head": "torso", "hood": "torso",
}


def main():
    with open(os.path.join(HERE, "layers.json"), encoding="utf-8") as f:
        data = json.load(f)
    root_x, root_y = data["rootX"], data["rootY"]
    layers = data["layers"]
    by_id = {layer["id"]: layer for layer in layers}

    def to_spine(p):
        return (p[0] - root_x, root_y - p[1])

    bones = [dict(name="root")]
    world = {"root": ((0.0, 0.0), 0.0)}  # 骨骼世界位置（Spine 坐标）和世界旋转（度）
    index = {"root": 0}

    def add_bone(name, parent, pos, rot=0.0, length=None):
        (ppos, prot) = world[parent]
        dx, dy = pos[0] - ppos[0], pos[1] - ppos[1]
        r = math.radians(-prot)
        lx, ly = dx * math.cos(r) - dy * math.sin(r), dx * math.sin(r) + dy * math.cos(r)
        bone = dict(name=name, parent=parent)
        if abs(lx) > 1e-4:
            bone["x"] = round(lx, 2)
        if abs(ly) > 1e-4:
            bone["y"] = round(ly, 2)
        if abs(rot - prot) > 1e-4:
            bone["rotation"] = round(rot - prot, 2)
        if length:
            bone["length"] = round(length, 2)
        index[name] = len(bones)
        bones.append(bone)
        world[name] = (pos, rot)

    # 静态骨骼（按父子依赖顺序）
    for name in ["torso", "leg_l", "leg_r", "arm_l", "belt", "arm", "forearm", "hand", "head", "hood"]:
        layer = by_id[name]
        add_bone(name, STATIC_PARENT[name], to_spine((layer["px"], layer["py"])))

    # 骨骼链：每根骨骼指向下一个关节，长度等于段长
    chain_bones = {}
    for cid, chain in CHAINS.items():
        pts = [to_spine(p) for p in chain["points"]]
        names = []
        for k in range(len(pts) - 1):
            a, b = pts[k], pts[k + 1]
            rot = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
            name = f"{cid}{k + 1}"
            add_bone(name, chain["parent"] if k == 0 else names[-1], a, rot, math.dist(a, b))
            names.append(name)
        chain_bones[cid] = names

    def to_local(bone_name, p):
        (bpos, brot) = world[bone_name]
        dx, dy = p[0] - bpos[0], p[1] - bpos[1]
        r = math.radians(-brot)
        return dx * math.cos(r) - dy * math.sin(r), dx * math.sin(r) + dy * math.cos(r)

    slots = []
    attachments = {}
    for layer in layers:  # layers.json 从底到顶，正好是绘制顺序
        lid = layer["id"]
        x, y, w, h = layer["x"], layer["y"], layer["width"], layer["height"]
        chain_ids = MESH_CHAINS.get(lid, [lid] if lid in CHAINS else None)
        if chain_ids is None:
            bone = lid
            cx, cy = to_local(bone, to_spine((x + w / 2, y + h / 2)))
            att = dict(x=round(cx, 2), y=round(cy, 2), width=w, height=h)
        else:
            bone = CHAINS[chain_ids[0]]["parent"]
            att = build_mesh(layer, [(CHAINS[c], chain_bones[c]) for c in chain_ids], bone, index, to_spine, to_local)
        slots.append(dict(name=lid, bone=bone, attachment=lid))
        attachments[lid] = {lid: att}

    animations = {"wind": build_wind(chain_bones)}

    skeleton = dict(
        skeleton=dict(hash="", spine="3.8.75", x=-root_x, y=root_y - data["height"],
                      width=data["width"], height=data["height"], images="./images/", audio=""),
        bones=bones,
        slots=slots,
        skins=[dict(name="default", attachments=attachments)],
        animations=animations,
    )
    out = os.path.join(HERE, "Back12.json")
    with open(out, "w", encoding="utf-8") as f:
        json.dump(skeleton, f, ensure_ascii=False, indent=1)
    print("written", out, "bones", len(bones), "slots", len(slots))


def chain_weights(chain, bone_names, parent_bone, p):
    """顶点 p（人物画布像素）在一条骨骼链上的权重 {骨骼: 权重} 和到链的距离"""
    pts = chain["points"]
    nseg = len(pts) - 1
    seg_start = [0.0]
    for k in range(nseg):
        seg_start.append(seg_start[-1] + math.dist(pts[k], pts[k + 1]))
    mids = [(seg_start[k] + seg_start[k + 1]) / 2 for k in range(nseg)]

    # 投影到骨骼链求弧长 s
    best, s = 1e18, 0.0
    for k in range(nseg):
        ax, ay = pts[k]
        bx, by = pts[k + 1]
        abx, aby = bx - ax, by - ay
        l2 = abx * abx + aby * aby
        t = max(0.0, min(1.0, ((p[0] - ax) * abx + (p[1] - ay) * aby) / l2)) if l2 > 1e-6 else 0.0
        d = (ax + abx * t - p[0]) ** 2 + (ay + aby * t - p[1]) ** 2
        if d < best:
            best, s = d, seg_start[k] + (seg_start[k + 1] - seg_start[k]) * t

    # 相邻骨骼之间平滑过渡
    a = b = 0
    wb = 0.0
    if s >= mids[-1]:
        a = b = nseg - 1
    elif s > mids[0]:
        for k in range(nseg - 1):
            if mids[k] <= s <= mids[k + 1]:
                a, b = k, k + 1
                f = (s - mids[k]) / max(mids[k + 1] - mids[k], 1e-4)
                wb = f * f * (3 - 2 * f)
                break

    # 根部一段固定在父骨骼上：默认按弧长；pin_radial 时按到挂点的直线距离，挂点附近一圈都不动
    pin_len = chain["pin"]
    if pin_len > 0:
        f = max(0.0, min(1.0, (math.dist(p, pts[0]) if chain.get("pin_radial") else s) / pin_len))
        pin = 1 - f * f * (3 - 2 * f)
    else:
        pin = 0.0

    weights = {}
    if pin > 0:
        weights[parent_bone] = pin
    weights[bone_names[a]] = weights.get(bone_names[a], 0) + (1 - pin) * (1 - wb)
    if wb > 0:
        weights[bone_names[b]] = weights.get(bone_names[b], 0) + (1 - pin) * wb
    return weights, math.sqrt(best)


def build_mesh(layer, chains, parent_bone, index, to_spine, to_local):
    x, y, w, h = layer["x"], layer["y"], layer["width"], layer["height"]
    cols = max(4, min(24, round(w / 12)))
    rows = max(3, min(18, round(h / 12)))

    # 顶点顺序：先外圈（hull，顺时针一圈），再内部
    ring = [(i, 0) for i in range(cols)] + [(cols, j) for j in range(rows)] + \
           [(i, rows) for i in range(cols, 0, -1)] + [(0, j) for j in range(rows, 0, -1)]
    interior = [(i, j) for j in range(1, rows) for i in range(1, cols)]
    order = ring + interior
    idx = {g: n for n, g in enumerate(order)}

    uvs, vertices = [], []
    for (i, j) in order:
        u, v = i / cols, j / rows
        p = (x + w * u, y + h * v)  # 人物画布像素
        uvs += [round(u, 5), round(v, 5)]

        # 每条链各算一份权重，按到链的距离反比混合（离哪条链近就主要跟哪条链走）
        parts = [chain_weights(chain, names, parent_bone, p) for chain, names in chains]
        if len(parts) == 1:
            mix = [1.0]
        else:
            inv = [1.0 / (d * d + 25.0) for _, d in parts]
            mix = [q / sum(inv) for q in inv]
        weights = {}
        for (wts, _), m in zip(parts, mix):
            for bone, wt in wts.items():
                weights[bone] = weights.get(bone, 0) + wt * m
        weights = {k: wt for k, wt in weights.items() if wt > 1e-3}
        total = sum(weights.values())

        sp = to_spine(p)
        vertices.append(len(weights))
        for bone, wt in weights.items():
            lx, ly = to_local(bone, sp)
            vertices += [index[bone], round(lx, 3), round(ly, 3), round(wt / total, 4)]

    triangles = []
    for j in range(rows):
        for i in range(cols):
            i0, i1, i2, i3 = idx[(i, j)], idx[(i + 1, j)], idx[(i, j + 1)], idx[(i + 1, j + 1)]
            triangles += [i0, i2, i3, i0, i3, i1]

    return dict(type="mesh", uvs=uvs, triangles=triangles, vertices=vertices,
                hull=len(ring), width=w, height=h)


def build_wind(chain_bones):
    timelines = {}
    steps = int(LOOP * FPS)
    for cid, names in chain_bones.items():
        c = CHAINS[cid]
        omega = 2 * math.pi * c["cycles"] / LOOP
        omega_f = 2 * math.pi * c.get("flutter_cycles", 0) / LOOP
        last = len(names) - 1
        for k, name in enumerate(names):
            amp = c["amp"] * c["growth"] ** k
            # 抖动只在后半段：第一根 0，到梢最强
            flutter = c.get("flutter", 0.0) * (k / last) ** 1.5 if last > 0 else 0.0
            lift = c.get("lift", 0.0) * (k + 1) / (last + 1)
            keys = []
            for n in range(steps + 1):
                t = n / FPS
                g = 0.5 + 0.5 * math.sin(2 * math.pi * t / LOOP + c["offset"])  # 阵风强弱 0..1
                gust = 1 - c["gust"] + c["gust"] * g
                phase = omega * t - k * c["lag"] + c["offset"]
                wave = 0.8 * math.sin(phase) + 0.2 * math.sin(2 * phase + 1.1)
                angle = amp * gust * wave
                angle += flutter * (0.4 + 0.6 * g) * math.sin(omega_f * t - k * 1.3 + c["offset"] * 2)
                angle += lift * (g - 0.5)
                key = {"time": round(t, 4), "angle": round(angle, 3)}
                if n == 0:
                    del key["time"]
                keys.append(key)
            timelines[name] = {"rotate": keys}
    return {"bones": timelines}


if __name__ == "__main__":
    main()
