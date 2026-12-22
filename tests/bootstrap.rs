use loom_page::Value;
use loom_page::keys::{Key, Taken};
use loom_page::look::Theme;
use loom_page::view::{Event, Logic, View};
use std::sync::Arc;

fn page() -> View {
    let document = loom_page::file::read(include_bytes!("../artifacts/bootstrap.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&document)), document);
    view.set_theme(Theme::default());
    view.resize(400.0, 720.0, 1.0);
    view.update(0.0);
    view
}

#[test]
fn theme_control_requires_host_and_emits_request() {
    let mut view = page();
    assert!(!view.tap("theme"));
    let action = view.slot("themeAction").unwrap();
    view.set(action, Value::string("Dark"));
    view.update(1.0);
    assert!(view.tap("theme"));
    view.update(2.0);
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| {
        matches!(event, Event::Named { name, args } if &*name == "toggleTheme" && args.is_empty())
    }));
    view.set(action, Value::string("Light"));
    view.update(3.0);
    assert_eq!(view.slots()[action], Value::string("Light"));
}

#[test]
fn list_realizes_different_rows_after_scrolling() {
    let mut view = page();
    let rows = |view: &View| {
        let drawing = view.drawing().unwrap();
        drawing.entries().iter()
            .filter_map(|entry| drawing.look(entry).name.strip_prefix("row-")?.parse::<usize>().ok())
            .collect::<Vec<_>>()
    };
    let first = rows(&view);
    assert!(first.contains(&0) && first.len() < 1000);
    let layout = view.layout().unwrap();
    let scroll = view.drawing().unwrap().entries().iter()
        .find(|e| layout.extent(e.item).is_some()).unwrap();
    let middle = layout.extent(scroll.item).unwrap().max / 2.0;
    assert!(middle > 10000.0);
    view.scrolled(scroll.id, middle, middle);
    view.update(1.0);
    let next = rows(&view);
    assert!(!next.contains(&0) && next.iter().any(|n| (450..550).contains(n)));
}

#[test]
fn counter_handles_taps_and_escape() {
    let mut view = page();
    let taps = view.slot("taps").unwrap();
    assert_eq!(view.slots()[taps], Value::Int(0));
    for (time, id, expected) in [
        (1.0, "increment", 1),
        (2.0, "increment", 2),
        (3.0, "reset", 0),
        (4.0, "increment", 1),
    ] {
        assert!(view.tap(id));
        view.update(time);
        assert_eq!(view.slots()[taps], Value::Int(expected));
    }
    let escape = Key {
        name: "escape",
        modifiers: 0,
        field: 0,
        down: true,
        repeats: false,
    };
    assert_eq!(view.key(&escape), Ok(Taken::Used));
    view.update(5.0);
    assert_eq!(view.slots()[taps], Value::Int(0));
}
