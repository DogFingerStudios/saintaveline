import React, { useState, useEffect, useRef } from "react";
import { createRoot } from "react-dom/client";
import { HubConnectionBuilder } from "@microsoft/signalr";
import "./style.css";

type Clock = {
  time: number;
  speed: number;
  playing: boolean;
  sequence: number;
  version: number;
};
type Point = { x: number; z: number };
type Place = Point & { id: string; name: string };
type Step = {
  who: string;
  start: number;
  finish: number;
  activity: string;
  from: string;
  to: string;
};
type Resident = { name: string; role: string };
type Person = Resident & Point & { color: string; step: Step; target: Place };
type Plan = {
  version: number;
  people: Resident[];
  places: Place[];
  events: Step[];
};
type Layer = { image: string; minX: number; minZ: number; size: number };
type Atlas = { world: Layer; harbour: Layer };
const palette = ["#ffca70", "#fe92aa", "#5ee3d8", "#c1a8ff", "#b5e682"];
const pad = (v: number) => String(Math.floor(v)).padStart(2, "0");
const stamp = (t: number) => pad(t / 3600) + ":" + pad((t / 60) % 60);
const clamp = (v: number, a: number, b: number) => Math.min(b, Math.max(a, v));
async function request(url: string, method = "GET") {
  const r = await fetch("/api/" + url, { method });
  if (!r.ok)
    throw Error((await r.json().catch(() => null))?.error || r.statusText);
  return r.json();
}

function MapView({
  atlas,
  people,
  places,
  selected,
  select,
  follow,
  setFollow,
}: {
  atlas: Atlas;
  people: Person[];
  places: Place[];
  selected: Person;
  select: (n: string) => void;
  follow: boolean;
  setFollow: (b: boolean) => void;
}) {
  const { world, harbour } = atlas;
  const overview = {
    x: world.minX + world.size / 2,
    z: world.minZ + world.size / 2,
    span: world.size,
  };
  const [view, set] = useState(overview);
  const [size, resize] = useState({ w: 800, h: 600 });
  const [mouse, hover] = useState<{ x: number; y: number } | null>(null);
  const node = useRef<HTMLDivElement>(null);
  const drag = useRef<{ x: number; y: number; moved: boolean } | null>(null);
  const min = Math.min(size.w, size.h);
  const unit = min / view.span;
  const center = follow ? selected : view;
  const px = (x: number) => size.w / 2 + (x - center.x) * unit;
  const py = (z: number) => size.h / 2 + (center.z - z) * unit;
  function change(x: number, z: number, span: number) {
    set({
      x: clamp(x, world.minX, world.minX + world.size),
      z: clamp(z, world.minZ, world.minZ + world.size),
      span,
    });
  }
  function zoom(f: number, x = size.w / 2, y = size.h / 2) {
    const span = clamp(view.span * f, 90, world.size);
    const diff = follow ? 0 : (view.span - span) / min;
    if (span === world.size && !follow) set(overview);
    else
      change(
        center.x + (x - size.w / 2) * diff,
        center.z - (y - size.h / 2) * diff,
        span,
      );
  }
  function pan(x: number, z: number) {
    setFollow(false);
    change(center.x + x / unit, center.z + z / unit, view.span);
  }
  const latest = useRef(pan);
  latest.current = pan;
  useEffect(() => {
    const el = node.current!;
    const ro = new ResizeObserver(() =>
      resize({ w: el.clientWidth, h: el.clientHeight }),
    );
    ro.observe(el);
    const keys = new Set<string>();
    const down = (e: KeyboardEvent) => {
      if (
        e.target instanceof HTMLInputElement ||
        e.ctrlKey ||
        e.metaKey ||
        e.altKey
      )
        return;
      keys.add(e.key.toLowerCase());
    };
    const up = (e: KeyboardEvent) => keys.delete(e.key.toLowerCase());
    const clear = () => keys.clear();
    window.addEventListener("keydown", down);
    window.addEventListener("keyup", up);
    window.addEventListener("blur", clear);
    let frame = 0,
      last = performance.now();
    function tick(now: number) {
      const x = +keys.has("d") - +keys.has("a"),
        z = +keys.has("w") - +keys.has("s");
      if (x || z) {
        const rate =
          (Math.min(now - last, 60) * el.clientHeight * 0.00072) /
          Math.hypot(x, z);
        latest.current(x * rate, z * rate);
      }
      last = now;
      frame = requestAnimationFrame(tick);
    }
    frame = requestAnimationFrame(tick);
    return () => {
      ro.disconnect();
      cancelAnimationFrame(frame);
      window.removeEventListener("keydown", down);
      window.removeEventListener("keyup", up);
      window.removeEventListener("blur", clear);
    };
  }, []);
  const markers = people.map((p) => {
    const x = px(p.x),
      y = py(p.z);
    let gap = 32;
    for (const q of people)
      if (q !== p)
        gap = Math.min(
          gap,
          Math.max(Math.abs(x - px(q.x)), Math.abs(y - py(q.z))),
        );
    const d = clamp(Math.min(gap - 4, 24000 / view.span), 7, 25);
    return {
      p,
      x,
      y,
      d,
      dist: mouse ? Math.hypot(mouse.x - x, mouse.y - y) : Infinity,
    };
  });
  const nearest = markers
    .filter((m) => m.dist <= Math.max(8, m.d / 2 + 1))
    .sort((a, b) => a.dist - b.dist)[0];
  const hits = nearest
    ? markers.filter((m) => Math.hypot(m.x - nearest.x, m.y - nearest.y) < 5)
    : [];
  function cycle() {
    if (!nearest) return;
    const index = hits.findIndex((m) => m.p === selected);
    select(index < 0 ? nearest.p.name : hits[(index + 1) % hits.length].p.name);
  }
  const layer = (l: Layer, opacity: number) => (
    <img
      draggable={false}
      alt=""
      src={"/api/maps/" + l.image}
      style={{
        left: px(l.minX),
        top: py(l.minZ + l.size),
        width: l.size * unit,
        opacity,
      }}
    />
  );
  const metres =
    [2000, 1000, 500, 200, 100, 50, 20, 10, 5].find((n) => n * unit <= 110) ??
    5;
  return (
    <div
      className="map"
      ref={node}
      onWheel={(e) => {
        const r = e.currentTarget.getBoundingClientRect();
        zoom(
          Math.exp(clamp(e.deltaY * (e.deltaMode ? 0.08 : 0.002), -0.6, 0.6)),
          e.clientX - r.left,
          e.clientY - r.top,
        );
      }}
      onPointerDown={(e) => {
        if (e.button !== 0 && e.button !== 1) return;
        e.currentTarget.setPointerCapture(e.pointerId);
        drag.current = { x: e.clientX, y: e.clientY, moved: false };
      }}
      onPointerMove={(e) => {
        const r = e.currentTarget.getBoundingClientRect(),
          d = drag.current;
        if (d) {
          const dx = e.clientX - d.x,
            dy = e.clientY - d.y;
          if (d.moved || Math.hypot(dx, dy) > 3) {
            pan(-dx, dy);
            drag.current = { x: e.clientX, y: e.clientY, moved: true };
            hover(null);
          }
        } else hover({ x: e.clientX - r.left, y: e.clientY - r.top });
      }}
      onPointerUp={() => {
        if (drag.current && !drag.current.moved) cycle();
        drag.current = null;
      }}
      onPointerLeave={() => hover(null)}
      onPointerCancel={() => (drag.current = null)}
    >
      {layer(world, 1)}
      {view.span < 2200 &&
        layer(harbour, clamp((2200 - view.span) / 1000, 0, 1))}
      {view.span < 2400 &&
        places.map((p) => (
          <div
            key={p.id}
            className="place"
            style={{ left: px(p.x), top: py(p.z) }}
          >
            {(selected.target === p ||
              view.span < 520 ||
              (mouse &&
                Math.hypot(px(p.x) - mouse.x, py(p.z) - mouse.y) < 10)) && (
              <span>{p.name}</span>
            )}
          </div>
        ))}
      <svg width="100%" height="100%">
        <line
          x1={px(selected.x)}
          y1={py(selected.z)}
          x2={px(selected.target.x)}
          y2={py(selected.target.z)}
          stroke={selected.color}
          strokeWidth="2"
          strokeDasharray="4 6"
        />
      </svg>
      {markers.map(({ p, x, y, d }) => (
        <div
          key={p.name}
          data-person={p.name}
          className={"pin " + (p === selected ? "chosen" : "")}
          style={{ left: x, top: y, width: d, height: d, background: p.color }}
        >
          {d >= 16 ? p.name[0] : ""}
        </div>
      ))}
      <section
        className="tools"
        onPointerDown={(e) => e.stopPropagation()}
        onPointerEnter={() => hover(null)}
      >
        <button
          onClick={() => {
            setFollow(false);
            set(overview);
          }}
        >
          Overview
        </button>
        <button
          className={follow ? "active" : ""}
          onClick={() => {
            change(center.x, center.z, view.span);
            setFollow(!follow);
          }}
        >
          Follow
        </button>
        <button onClick={() => zoom(1.5)}>−</button>
        <button onClick={() => zoom(1 / 1.5)}>+</button>
      </section>
      <small className="guide">WASD / drag to pan · Scroll to zoom</small>
      <small className="scale" style={{ width: metres * unit }}>
        {metres >= 1000 ? metres / 1000 + " km" : metres + " m"}
      </small>
      {mouse && hits.length > 0 && (
        <div
          className="tip"
          style={{
            left: Math.max(
              4,
              mouse.x + 278 < size.w ? mouse.x + 13 : mouse.x - 270,
            ),
            top: clamp(mouse.y - 12, 5, size.h - 70 * hits.length - 40),
          }}
        >
          {hits.map(({ p }) => (
            <div key={p.name}>
              <b style={{ color: p.color }}>{p.name}</b> · {p.role}
              <br />
              {p.step.activity} · {p.target.name}
            </div>
          ))}
          {hits.length > 1 && <small>Click to cycle residents</small>}
        </div>
      )}
    </div>
  );
}

function App() {
  const [plan, load] = useState<Plan>();
  const [atlas, setAtlas] = useState<Atlas>();
  const [clock, setClock] = useState<Clock>();
  const [issue, error] = useState("");
  const [connected, online] = useState(false);
  const [selection, select] = useState("");
  const [search, filter] = useState("");
  const [follow, setFollow] = useState(false);
  const [preview, scrub] = useState<number | null>(null);
  const [left, leftWidth] = useState(235),
    [right, rightWidth] = useState(310);
  const [log, showLog] = useState(true);
  const active = useRef<HTMLButtonElement>(null);
  function accept(c: Clock) {
    setClock((old) => (old && old.sequence > c.sequence ? old : c));
  }
  async function control(action: string, value?: number) {
    try {
      const c = await request(
        "simulation/" + action + (value === undefined ? "" : "?value=" + value),
        "POST",
      );
      accept(c);
      error("");
    } catch (e) {
      error(String(e));
    }
  }
  useEffect(() => {
    const hub = new HubConnectionBuilder()
      .withUrl("/api/clock")
      .withAutomaticReconnect()
      .build();
    async function sync() {
      setClock(await request("simulation"));
      load(await request("plan"));
      setAtlas(await request("maps/MapDefinition.json"));
      online(true);
      error("");
    }
    hub.on("clock", accept);
    hub.onreconnecting(() => online(false));
    hub.onreconnected(sync);
    hub.onclose(() => online(false));
    hub
      .start()
      .then(sync)
      .catch((e) => error(String(e)));
    return () => {
      void hub.stop();
    };
  }, []);
  useEffect(() => {
    if (clock && plan && clock.version !== plan.version)
      request("plan")
        .then(load)
        .catch((e) => error(String(e)));
  }, [clock?.version, plan?.version]);
  const t = preview ?? clock?.time ?? 0;
  const events = plan?.events.filter((e) => e.start <= t).reverse() ?? [];
  const people: Person[] =
    plan?.people.map((p, i) => {
      const step = events.find((e) => e.who === p.name)!;
      const a = plan.places.find((l) => l.id === step.from)!,
        b = plan.places.find((l) => l.id === step.to)!;
      const f = (t - step.start) / (step.finish - step.start);
      return {
        ...p,
        step,
        target: b,
        color: palette[i % palette.length],
        x: a.x + (b.x - a.x) * f,
        z: a.z + (b.z - a.z) * f,
      };
    }) ?? [];
  const chosen = people.find((p) => p.name === selection) ?? people[0];
  useEffect(() => {
    // AI: Some browsers return a promise from scrollIntoView. React expects only a cleanup function or undefined.
    active.current?.scrollIntoView({ block: "nearest" });
  }, [chosen?.step, right === 0]);
  if (!clock || !atlas || !plan)
    return <main>{issue || "Connecting to Saint Aveline…"}</main>;
  function split(side: number) {
    return (
      <div
        className="split"
        onPointerDown={(e) => e.currentTarget.setPointerCapture(e.pointerId)}
        onPointerMove={(e) => {
          if (!e.currentTarget.hasPointerCapture(e.pointerId)) return;
          if (side === 1)
            leftWidth(
              clamp(e.clientX, 200, Math.min(420, innerWidth - right - 350)),
            );
          else
            rightWidth(
              clamp(
                innerWidth - e.clientX,
                265,
                Math.min(500, innerWidth - left - 350),
              ),
            );
        }}
      />
    );
  }
  return (
    <>
      <header>
        <div className="brand">
          SAINT AVELINE<small>POPULATION / TUESDAY</small>
        </div>
        <strong>
          {stamp(t)}:{pad(t % 60)}
        </strong>
        <button
          className="active"
          onClick={() => control(clock.playing ? "pause" : "play")}
        >
          {clock.playing ? "Pause" : "Play"}
        </button>
        <button onClick={() => control("next-event")}>Next event</button>
        <button onClick={() => control("reset")}>Reset</button>
        <nav>
          {[1, 10, 60, 600, 3600, 86400].map((n) => (
            <button
              key={n}
              className={clock.speed === n ? "active" : ""}
              onClick={() => control("speed", n)}
            >
              {n}×
            </button>
          ))}
        </nav>
        <button
          title="Read Tuesday.json again and reset to 07:50"
          onClick={() => control("reload")}
        >
          Reload
        </button>
      </header>
      {(!connected || issue) && (
        <div className="error">{issue || "Disconnected · Reconnecting…"}</div>
      )}
      <main>
        {left > 0 && (
          <>
            <aside style={{ width: left }}>
              <h3>
                Residents · {people.length}
                <button onClick={() => leftWidth(0)}>‹</button>
              </h3>
              <input
                type="search"
                placeholder="Search name or role"
                value={search}
                onChange={(e) => filter(e.target.value)}
              />
              <div className="scroll">
                {people
                  .filter((p) =>
                    (p.name + " " + p.role)
                      .toLowerCase()
                      .includes(search.toLowerCase()),
                  )
                  .map((p) => (
                    <button
                      key={p.name}
                      className={"person " + (chosen === p ? "current" : "")}
                      style={{ borderLeftColor: p.color }}
                      onClick={() => {
                        select(p.name);
                        setFollow(true);
                      }}
                    >
                      <b>{p.name}</b>
                      <small>{p.role}</small>
                      <em>{p.step.activity}</em>
                    </button>
                  ))}
              </div>
            </aside>
            {split(1)}
          </>
        )}
        <article>
          <MapView
            atlas={atlas}
            people={people}
            places={plan.places}
            selected={chosen}
            select={select}
            follow={follow}
            setFollow={setFollow}
          />
          <h3>
            {!left && <button onClick={() => leftWidth(235)}>Residents</button>}
            Event log · newest first
            {!right && (
              <button onClick={() => rightWidth(310)}>Inspector</button>
            )}
            <button onClick={() => showLog(!log)}>
              {log ? "Hide" : "Show"}
            </button>
          </h3>
          {log && (
            <div className="scroll events">
              {events.map((e) => (
                <button
                  key={e.who + e.start}
                  onClick={() => {
                    select(e.who);
                    control("seek", e.start);
                  }}
                >
                  <em>{stamp(e.start)}</em>
                  <b>{e.who}</b>
                  <span>
                    {e.activity} ·{" "}
                    {plan.places.find((p) => p.id === e.to)?.name}
                  </span>
                </button>
              ))}
            </div>
          )}
        </article>
        {right > 0 && (
          <>
            {split(-1)}
            <aside style={{ width: right }}>
              <h3>
                Inspector<button onClick={() => rightWidth(0)}>›</button>
              </h3>
              <section className="bio">
                <h2>{chosen.name}</h2>
                <em>{chosen.step.activity}</em>
                <p>
                  {chosen.step.from === chosen.step.to ? "At" : "To"}{" "}
                  {chosen.target.name} · {stamp(chosen.step.finish)}
                </p>
                <small>
                  X {chosen.x.toFixed(0)}　Z {chosen.z.toFixed(0)}　/　
                  {chosen.role}
                </small>
              </section>
              <h3>Routine · click to seek</h3>
              <div className="scroll">
                {plan.events
                  .filter((e) => e.who === chosen.name)
                  .map((e) => (
                    <button
                      key={e.start}
                      ref={e === chosen.step ? active : null}
                      className={
                        "entry " +
                        (e === chosen.step
                          ? "current"
                          : e.start < t
                            ? "past"
                            : "")
                      }
                      onClick={() => {
                        control("seek", e.start);
                        setFollow(true);
                      }}
                    >
                      <span>{stamp(e.start)}</span>
                      {e.activity}
                    </button>
                  ))}
              </div>
            </aside>
          </>
        )}
      </main>
      <footer>
        <div className="marks">
          {plan.events
            .filter((e) => e.who === chosen.name)
            .map((e) => (
              <i key={e.start} style={{ left: e.start / 864 + "%" }} />
            ))}
        </div>
        <input
          type="range"
          aria-label="Time of day"
          min="0"
          max="86400"
          value={Math.floor(t)}
          onPointerDown={() => control("pause")}
          onChange={(e) => scrub(+e.target.value)}
          onPointerUp={async (e) => {
            await control("seek", +e.currentTarget.value);
            scrub(null);
          }}
          onKeyUp={async (e) => {
            await control("seek", +e.currentTarget.value);
            scrub(null);
          }}
          onBlur={() => scrub(null)}
          onPointerCancel={() => scrub(null)}
        />
        <div className="hours">
          {Array.from({ length: 13 }, (_, i) => (
            <button key={i} onClick={() => control("seek", 7200 * i)}>
              {pad(2 * i)}:00
            </button>
          ))}
        </div>
      </footer>
    </>
  );
}
createRoot(document.getElementById("root")!).render(<App />);
