use loom_page::{PropKey, Value};
use loom_page::look::{Font, NamedFont, Theme};
use loom_page::view::{Logic, View};
use std::sync::Arc;

fn chat_theme() -> Theme {
    let mut theme = Theme::default();
    theme.fonts.insert("message".into(), NamedFont {
        font: Font { family: "Inter, Open Sans, Segoe UI".into(), size: 12., weight: 400, flags: 0 },
        line_height: 0.,
    });
    theme
}

fn state<'a>(view: &'a View, name: &str) -> &'a Value {
    &view.slots()[view.slot(name).unwrap()]
}

fn record(pairs: &[(&str, Value)]) -> Value {
    Value::Record(loom_page::Record::from_pairs(
        pairs.iter().map(|(key, value)| ((*key).into(), value.clone())),
    ))
}

#[test]
fn cloud_draft_seeds_only_an_untouched_composer_on_open() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(1100., 750., 1.);
    view.update(0.);
    assert!(view.send("connected", &[]));
    for key in ["hasTextFields", "messaging"] {
        view.set(view.slot(key).unwrap(), Value::Bool(true));
    }
    let directory = |v: &mut View, date: i64, body: &str| {
        let tabs = Value::list(vec![record(&[("listId", Value::Int(0))])]);
        let rows = Value::list([11, 22].map(|id| record(&[
            ("id", Value::Int(id)), ("name", Value::string("Chat")),
            ("unread", Value::Int(0)), ("writable", Value::Bool(true)),
            ("draftDate", Value::Int(date)), ("composerDraft", Value::string(if id == 11 { body } else { "" })),
            ("messages", Value::list(vec![record(&[("text", Value::string("Preview"))])])),
        ])).to_vec());
        assert!(v.send("directory", &[tabs, Value::Int(0), rows, Value::Int(0)]));
    };
    directory(&mut view, 1, "cloud");
    view.update(1.);
    assert!(view.tap("chat-11"));
    view.update(2.);
    assert_eq!(state(&view, "draft"), &Value::string("cloud"));
    directory(&mut view, 2, "fresh");
    view.update(3.);
    assert_eq!(state(&view, "draft"), &Value::string("cloud"));
    let round_trip = |v: &mut View, time: f64| {
        assert!(v.tap("chat-22"));
        v.update(time);
        assert_eq!(state(v, "draft"), &Value::string(""));
        assert!(v.tap("chat-11"));
        v.update(time + 0.1);
    };
    round_trip(&mut view, 4.);
    assert_eq!(state(&view, "draft"), &Value::string("fresh"));
    view.set(view.slot("draft").unwrap(), Value::string("local"));
    directory(&mut view, 3, "newer");
    view.update(5.);
    round_trip(&mut view, 6.);
    assert_eq!(state(&view, "draft"), &Value::string("local"));
    view.set(view.slot("draft").unwrap(), Value::string(""));
    view.update(7.);
    round_trip(&mut view, 8.);
    assert_eq!(state(&view, "draft"), &Value::string(""));
    directory(&mut view, 4, "next");
    view.update(9.);
    round_trip(&mut view, 10.);
    assert_eq!(state(&view, "draft"), &Value::string("next"));
    assert!(!std::iter::from_fn(|| view.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, .. } if &*name == "sendText")));
    assert!(view.send("historyLoaded", &[Value::Int(11), Value::list(vec![])]));
    view.update(11.);
    assert!(view.tap("send"));
    view.update(12.);
    assert!(view.tap("chat-22"));
    view.update(13.);
    assert!(view.send("sent", &[Value::Int(11), Value::Int(1), Value::Bool(true)]));
    view.update(14.);
    assert!(view.tap("chat-11"));
    view.update(15.);
    assert_eq!(state(&view, "draft"), &Value::string(""));
    assert_eq!(state(&view, "pendingTicket"), &Value::Int(0));
    directory(&mut view, 5, "before send");
    view.update(16.);
    round_trip(&mut view, 17.);
    assert!(view.send("historyLoaded", &[Value::Int(11), Value::list(vec![])]));
    view.update(18.);
    assert!(view.tap("send"));
    view.update(19.);
    directory(&mut view, 6, "during send");
    view.update(20.);
    round_trip(&mut view, 21.);
    assert_eq!(state(&view, "draft"), &Value::string("before send"));
    assert!(view.send("sent", &[Value::Int(11), Value::Int(1), Value::Bool(true)]));
    assert_eq!(state(&view, "pendingTicket"), &Value::Int(2));
    assert!(view.send("sent", &[Value::Int(11), Value::Int(2), Value::Bool(true)]));
    view.update(22.);
    round_trip(&mut view, 23.);
    assert_eq!(state(&view, "draft"), &Value::string("during send"));
}

#[test]
fn archive_and_search_preserve_folder_order_and_keyboard_navigation() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(1100., 750., 1.);
    view.update(0.);
    assert!(view.send("connected", &[]));
    let tabs = Value::list([7, 0, 9].map(|id| record(&[
        ("id", Value::string(&id.to_string())), ("listId", Value::Int(id)),
        ("title", Value::string("Test")), ("titleWidth", Value::Int(30)),
        ("titleHeight", Value::Int(16)), ("badgeText", Value::string("")),
        ("badgeWidth", Value::Int(0)), ("badgeHeight", Value::Int(0)),
        ("hasArchive", Value::Bool(id == 0)),
    ])).to_vec());
    let row = |id, outside| record(&[
        ("id", Value::Int(id)), ("name", Value::string("Test")), ("outside", Value::Bool(outside)),
        ("unread", Value::Int(0)), ("messages", Value::list(vec![record(&[("text", Value::string("Body"))])])),
    ]);
    let directory = |v: &mut View, id, rows| assert!(v.send("directory", &[
        tabs.clone(), Value::Int(id), Value::list(rows), Value::Int(0)]));
    let main = vec![row(10, false), row(20, false), row(30, true)];
    directory(&mut view, 0, main.clone());
    view.update(1.);
    assert!(!view.tap("chat-30"));
    let menu = view.slot("attachmentMenuOpen").unwrap();
    view.set(menu, Value::Bool(true));
    assert!(view.tap("archive"));
    view.update(2.);
    assert_eq!(state(&view, "attachmentMenuOpen"), &Value::Bool(false));
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, args } if &*name == "openFolder" && args == [Value::Int(-2)])));
    directory(&mut view, -2, vec![row(30, false)]);
    directory(&mut view, 0, main.clone());
    view.update(3.);
    assert_eq!(state(&view, "loadedFolder"), &Value::Int(-2));
    assert!(!view.tap("chat-10"));
    view.set(menu, Value::Bool(true));
    assert!(view.tap("chat-30"));
    assert_eq!(state(&view, "attachmentMenuOpen"), &Value::Bool(false));
    assert!(view.tap("tabs.item.chats"));
    directory(&mut view, 0, main);
    view.update(4.);
    assert_eq!(state(&view, "folder"), &Value::Int(1));
    assert!(!view.tap("chat-30"));
    view.set(view.slot("query").unwrap(), Value::string("Test"));
    assert!(view.send("searchResults", &[Value::string("Test"), Value::list(vec![])]));
    view.update(5.);
    assert!(!view.tap("chat-10"));
    assert!(view.send("searchResults", &[Value::string("Test"), Value::list(vec![Value::Int(20), Value::Int(30), Value::Int(10)])]));
    assert!(view.send("searchResults", &[Value::string("old"), Value::list(vec![])]));
    view.update(6.);
    view.set(menu, Value::Bool(true));
    assert!(view.send("shortcut", &[Value::string("latest")]));
    assert_eq!(state(&view, "attachmentMenuOpen"), &Value::Bool(false));
    assert!(view.send("shortcut", &[Value::string("previousChat")]));
    view.update(7.);
    assert_eq!(state(&view, "selected"), &Value::Int(20));
    assert!(view.send("shortcut", &[Value::string("nextChat")]));
    view.update(8.);
    assert_eq!(state(&view, "selected"), &Value::Int(30));
    for (command, expected) in [("lastChat", 10), ("nextChat", 10), ("firstChat", 20)] {
        assert!(view.send("shortcut", &[Value::string(command)]));
        assert_eq!(state(&view, "selected"), &Value::Int(expected));
    }
    assert!(view.send("shortcut", &[Value::string("nextFolder")]));
    view.update(9.);
    assert_eq!(state(&view, "folder"), &Value::Int(2));
    directory(&mut view, 9, vec![row(20, false)]);
    view.update(10.);
    assert_eq!(state(&view, "query"), &Value::string(""));
    assert!(!view.tap("chat-30"));
    assert!(view.send("shortcut", &[Value::string("nextFolder")]));
    assert_eq!(state(&view, "folder"), &Value::Int(2));
    assert!(view.send("shortcut", &[Value::string("previousFolder")]));
    assert_eq!(state(&view, "folder"), &Value::Int(1));
    assert!(view.send("shortcut", &[Value::string("archive")]));
    assert_eq!(state(&view, "archive"), &Value::Bool(true));
    assert_eq!(state(&view, "detail"), &Value::Bool(false));
}

#[test]
fn reply_jump_loads_contiguous_history_and_respects_cancellation() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(1100., 750., 1.);
    view.update(0.);
    assert!(view.send("connected", &[]));
    view.set(view.slot("messaging").unwrap(), Value::Bool(true));
    let tabs = Value::list(vec![record(&[("listId", Value::Int(0))])]);
    let rows = Value::list(vec![record(&[
        ("id", Value::Int(11)), ("name", Value::string("Chat")), ("unread", Value::Int(0)),
        ("messages", Value::list(vec![record(&[("text", Value::string("Preview"))])])),
    ])]);
    assert!(view.send("directory", &[tabs, Value::Int(0), rows, Value::Int(0)]));
    view.update(1.);
    assert!(view.tap("chat-11"));
    let load = |v: &mut View, first: i64| {
        let rows = Value::list((first..=300).map(|id| record(&[
            ("id", Value::Int(id)), ("text", Value::string("History")),
            ("reply", Value::Int(match id { 300 => 85, 85 => 84, _ => 0 })),
            ("mine", Value::Bool(false)), ("at", Value::string("11:30")),
        ])).collect());
        assert!(v.send("historyLoaded", &[Value::Int(11), rows]));
    };
    let older = |v: &mut View, cursor| std::iter::from_fn(|| v.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, args } if &*name == "older" &&
        args == [Value::Int(11), Value::Int(cursor)]));
    let distance = |v: &View| {
        let Value::Record(g) = state(v, "historyGeometry") else { panic!() };
        g.get("fromBottom").unwrap().as_finite_double().unwrap()
    };
    load(&mut view, 201);
    view.update(2.);
    view.update(3.);
    assert!(view.tap("reply-300"));
    view.update(4.);
    assert!(older(&mut view, 201));
    assert!(view.send("shortcut", &[Value::string("latest")]));
    load(&mut view, 102);
    view.update(5.);
    view.update(6.);
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(0));
    assert!(distance(&view) <= 1.);
    assert!(!older(&mut view, 102));
    assert!(view.tap("reply-300"));
    view.update(7.);
    assert!(older(&mut view, 102));
    load(&mut view, 90);
    view.update(8.);
    view.update(9.);
    assert!(older(&mut view, 90));
    load(&mut view, 3);
    view.update(10.);
    view.update(11.);
    view.update(12.);
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(0));
    let reply_corners = |view: &mut View, now| {
        let items = view.items();
        let mut stack = vec![items.root()];
        let target = loop {
            let item = stack.pop().expect("target row");
            if items.value_of(view.document(), item, PropKey::Id).as_ref().and_then(Value::as_str)
                == Some("reply-85") { break item; }
            stack.extend(items.children(item));
        };
        view.corners(items.id(target), now).unwrap()
    };
    let corners = reply_corners(&mut view, 12.);
    let Value::Record(g) = state(&view, "historyGeometry") else { panic!() };
    let center = g.get("rootY").unwrap().as_finite_double().unwrap()
        + g.get("height").unwrap().as_finite_double().unwrap() / 2.;
    assert!(corners.iter().all(|&(_, y)| (y - center).abs() < 60.), "{corners:?}");
    assert!(view.send("shortcut", &[Value::string("latest")]));
    view.update(13.);
    view.update(14.);
    assert!(distance(&view) <= 1.);
    assert!(view.tap("reply-300"));
    view.update(15.);
    view.update(16.);
    assert!(!older(&mut view, 3));
    // Lazy rows can change the estimated content height without moving the reply.
    let repeated = reply_corners(&mut view, 16.);
    assert!(corners.iter().zip(&repeated).all(|((_, y), (_, again))| (y - again).abs() < 2.),
        "first {corners:?}, repeated {repeated:?}");
    assert!(view.send("shortcut", &[Value::string("latest")]));
    load(&mut view, 201);
    view.update(17.);
    view.update(18.);
    assert!(view.tap("reply-300"));
    view.update(19.);
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(85));
    view.update(36.);
    view.update(37.);
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(0));
    load(&mut view, 3);
    view.update(38.);
    view.update(39.);
    assert!(distance(&view) <= 1.);
}

#[test]
fn live_folders_route_by_id_and_ignore_late_history() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(1100., 750., 1.);
    view.update(0.);
    assert!(view.send("connected", &[]));
    view.update(1.);
    assert!(!view.tap("chat-0"));
    let tabs = Value::list([7, 0, 9, 42].map(|id| record(&[
        ("id", Value::string(&id.to_string())), ("listId", Value::Int(id)),
        ("title", Value::string("Test")), ("titleWidth", Value::Int(30)),
        ("titleHeight", Value::Int(16)), ("badgeText", Value::string("")),
        ("badgeWidth", Value::Int(0)), ("badgeHeight", Value::Int(0)),
    ])).to_vec());
    let chat = -1001234567890;
    let rows = Value::list(vec![record(&[
        ("id", Value::Int(chat)), ("name", Value::string("Example")),
        ("initials", Value::string("E")), ("tint", Value::string("#4097c9")),
        ("photo", Value::Int(1234)), ("online", Value::Bool(true)),
        ("writable", Value::Bool(true)), ("outbox", Value::Int(0)),
        ("unread", Value::Int(2)), ("status", Value::string("")),
        ("messages", Value::list(vec![record(&[("text", Value::string("Preview")), ("at", Value::string("12:00"))])])),
    ])]);
    assert!(view.send("directory", &[tabs.clone(), Value::Int(0), Value::list(vec![]), Value::Int(2)]));
    view.update(2.);
    assert_eq!(state(&view, "folder"), &Value::Int(1));
    assert!(view.tap("folder.42"));
    view.update(3.);
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| {
        matches!(event, loom_page::view::Event::Named { name, .. } if &*name == "openFolder")
    }));
    assert!(view.send("directory", &[tabs, Value::Int(42), rows, Value::Int(2)]));
    view.update(4.);
    let has_photo = |view: &mut View, key: &str, size: f64, time: f64| {
        let mut stack = vec![view.items().root()];
        while let Some(it) = stack.pop() {
            stack.extend(view.items().children(it));
            let image = view.items().value_of(view.document(), it, PropKey::Image);
            if image.as_ref().and_then(Value::as_str) != Some(key) {
                continue;
            }
            if let Some(c) = view.corners(view.items().id(it), time) {
                if (c[1].0 - c[0].0 - size).abs() < 0.1 {
                    return true;
                }
            }
        }
        false
    };
    assert!(has_photo(&mut view, "avatar:1234", 50., 4.), "chat row");
    view.set(view.slot("readyAvatars").unwrap(), Value::list(vec![Value::Int(1234)]));
    view.update(4.5);
    assert!(has_photo(&mut view, "loaded:1234", 50., 4.5), "loaded row");
    assert!(view.tap("chat--1001234567890"));
    view.update(5.);
    assert_eq!(state(&view, "selected"), &Value::Int(chat));
    assert!(has_photo(&mut view, "loaded:1234", 32., 5.), "conversation header");
    assert!(!view.tap("send"));
    check_message_stamps(&mut view, chat);
    let history = Value::list(vec![record(&[("id", Value::Int(123)), ("text", Value::string("Example")),
        ("edited", Value::Bool(true)), ("spans", Value::list(vec![
            record(&[("text", Value::string("Ex")), ("weight", Value::string("bold"))]),
            record(&[("text", Value::string("ample")), ("italic", Value::Bool(true))]),
        ])),
        ("day", Value::string("Сегодня")), ("dayWidth", Value::Int(60)),
        ("unreadLabel", record(&[("text", Value::string("Unread")), ("w", Value::Int(42)), ("h", Value::Int(18))])),
        ("mine", Value::Bool(false)), ("at", Value::string("11:30"))])]);
    assert!(view.send("historyLoaded", &[Value::Int(chat), history.clone()]));
    view.update(6.);
    let items = view.items();
    let mut stack = vec![items.root()];
    let mut separators = Vec::new();
    while let Some(idx) = stack.pop() {
        stack.extend(items.children(idx));
        if items.value_of(view.document(), idx, PropKey::Id).as_ref().and_then(Value::as_str)
            == Some("history-unread") {
            separators.push(items.id(idx));
        }
    }
    assert_eq!(separators.len(), 1);
    let corners = view.corners(separators[0], 6.).unwrap();
    assert!((corners[2].1 - corners[0].1 - 32.).abs() < 1.);
    assert!(view.layout().unwrap().framed().iter().any(|&item| {
        view.items().value_of(view.document(), item, PropKey::Spans)
            .as_ref().and_then(Value::as_list).is_some_and(|runs| runs.len() == 2)
    }));
    assert!(view.send("historyLoaded", &[Value::Int(777), Value::list(vec![])]));
    view.update(7.);
    assert_eq!(state(&view, "historyRows"), &history);
    for key in ["hasTextFields", "messaging", "windowActive"] {
        view.set(view.slot(key).unwrap(), Value::Bool(true));
    }
    view.update(8.);
    view.update(9.);
    let mut viewed = false;
    while let Some(event) = view.next_event() {
        if let loom_page::view::Event::Named { name, args } = event {
            if &*name == "viewed" {
                assert_eq!(args, [Value::Int(chat), Value::Int(123)]);
                viewed = true;
            }
        }
    }
    assert!(viewed, "{:?}", state(&view, "historyGeometry"));
    view.set(view.slot("draft").unwrap(), Value::string("Hello"));
    view.set(view.slot("replying").unwrap(), Value::Int(123));
    view.update(10.);
    assert!(view.tap("send"));
    view.update(11.);
    assert_eq!(state(&view, "pendingTicket"), &Value::Int(1));
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, args } if &*name == "sendText" &&
        args == [Value::Int(chat), Value::string("Hello"), Value::Int(123), Value::Int(1)])));
    assert!(view.send("sent", &[Value::Int(chat), Value::Int(1), Value::Bool(false)]));
    view.update(12.);
    assert_eq!(state(&view, "draft"), &Value::string("Hello"));
    assert!(view.tap("send"));
    view.update(13.);
    assert!(view.send("sent", &[Value::Int(chat), Value::Int(2), Value::Bool(true)]));
    view.update(14.);
    assert_eq!(state(&view, "draft"), &Value::string(""));
    assert_eq!(state(&view, "replying"), &Value::Int(0));

    let page = |start: i64| Value::list((start..=200).map(|id| record(&[
        ("id", Value::Int(id)), ("text", Value::string("History")),
        ("at", Value::string("10:30")), ("mine", Value::Bool(false)),
    ])).collect());
    assert!(view.send("historyLoaded", &[Value::Int(chat), page(101)]));
    view.update(15.);
    view.update(16.);
    assert!(view.send("historyWheel", &[Value::Int(500), Value::Int(300), Value::Int(20000)]));
    view.update(17.);
    view.update(18.);
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, args } if &*name == "older" &&
        args == [Value::Int(chat), Value::Int(101)])), "{:?}", state(&view, "historyGeometry"));
    let distance = |v: &View| {
        let Value::Record(g) = state(v, "historyGeometry") else { panic!() };
        g.get("fromBottom").unwrap().as_finite_double().unwrap()
    };
    let before = distance(&view);
    assert!(view.send("historyLoaded", &[Value::Int(chat), page(1)]));
    view.update(19.);
    view.update(20.);
    view.update(20.1);
    assert!((distance(&view) - before).abs() < 60., "{before} -> {}", distance(&view));
    assert!(view.tap("chat--1001234567890"));
    view.update(21.);
    assert_eq!(state(&view, "historyRows"), &page(1));
    assert!(view.tap("tabs.item.contacts"));
    let peer = record(&[("id", Value::Int(42)), ("name", Value::string("Contact")),
        ("initials", Value::string("C")), ("status", Value::string("")),
        ("tint", Value::string("#4097c9")), ("photo", Value::Int(0))]);
    assert!(view.send("contactsLoaded", &[Value::list(vec![peer])]));
    view.update(22.);
    assert!(view.tap("contact-42"));
    view.update(23.);
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, args } if &*name == "openContact" &&
        args == [Value::Int(42)])));
    assert!(view.send("contactReady", &[Value::Int(999)]));
    assert_eq!(state(&view, "selected"), &Value::Int(chat));
    assert!(view.tap("tabs.item.calls"));
    let call = record(&[("id", Value::string("42:1")), ("name", Value::string("Contact")),
        ("initials", Value::string("C")), ("status", Value::string("Missed")),
        ("failed", Value::Bool(true)), ("date", Value::string("12:00")),
        ("tint", Value::string("#4097c9")), ("photo", Value::Int(0))]);
    assert!(view.send("callsLoaded", &[Value::list(vec![call]), Value::Bool(true),
        Value::Bool(true), Value::Bool(false)]));
    view.update(24.);
    view.update(25.);
    assert_eq!(state(&view, "mainTab"), &Value::string("calls"));
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| matches!(event,
        loom_page::view::Event::Named { name, .. } if &*name == "moreCalls")));
    assert!(view.send("shortcut", &[Value::string("find")]));
    view.update(26.);
    assert_eq!(state(&view, "mainTab"), &Value::string("chats"));
    assert_eq!(state(&view, "selected"), &Value::Int(chat));
    assert!(view.send("shortcut", &[Value::string("latest")]));
    view.update(27.);
    view.update(28.);
    assert!(distance(&view) <= 1.);
    assert!(view.send("shortcut", &[Value::string("settings")]));
    let account = record(&[("name", Value::string("Example")), ("username", Value::string("fixture")),
        ("initials", Value::string("E")), ("tint", Value::string("#4097c9")), ("photo", Value::Int(1234))]);
    assert!(view.send("accountLoaded", &[account]));
    view.update(29.);
    assert_eq!(state(&view, "mainTab"), &Value::string("settings"));
    assert!(view.layout().unwrap().framed().iter().any(|&item| {
        view.items().value_of(view.document(), item, PropKey::Text).as_ref().and_then(Value::as_str)
            == Some("@fixture")
    }));
}

fn check_message_stamps(view: &mut View, chat: i64) {
    // At 1100 DIP the original textColumn reaches its 450 DIP cap.
    for (n, (single, last, expected)) in [(true, 120, 2.), (false, 40, 17.), (false, 116, 32.)]
        .into_iter().enumerate()
    {
        let row = record(&[
            ("id", Value::Int(900)), ("text", Value::string("Example")),
            ("at", Value::string("11:30")), ("mine", Value::Bool(false)),
            ("measuredAt", Value::Int(450)), ("textWidth", Value::Int(120)),
            ("textHeight", Value::Int(if single { 15 } else { 30 })),
            ("lastWidth", Value::Int(last)), ("singleLine", Value::Bool(single)),
            ("timeWidth", Value::Int(29)), ("stampHeight", Value::Int(15)),
        ]);
        let time = 5.1 + 0.2 * n as f64;
        assert!(view.send("historyLoaded", &[Value::Int(chat), Value::list(vec![row])]));
        view.update(time);
        let mut stamp = None;
        let mut text = None;
        let mut stack = vec![view.items().root()];
        while let Some(idx) = stack.pop() {
            stack.extend(view.items().children(idx));
            let prop = |key| view.items().value_of(view.document(), idx, key);
            if prop(PropKey::Id).as_ref().and_then(Value::as_str) == Some("stamp-900") {
                stamp = Some(view.items().id(idx));
            }
            if let Some([Value::Record(span)]) = prop(PropKey::Spans).as_ref().and_then(Value::as_list) {
                if span.get("text").and_then(Value::as_str) == Some("Example") {
                    text = Some(view.items().id(idx));
                }
            }
        }
        let body = view.corners(text.expect("body"), time).unwrap()[0];
        let frame = view.corners(stamp.expect("timestamp frame"), time).unwrap();
        let meta = frame[0];
        let width = frame.iter().map(|p| p.0 - meta.0).fold(0., f64::max);
        assert!((width - 32.).abs() < 1., "status width={width}");
        let Value::Record(g) = state(view, "historyGeometry") else { panic!() };
        let left = g.get("rootX").unwrap().as_finite_double().unwrap();
        // historyInset + tail + bubblePadding
        assert!((body.0 - left - 30.).abs() < 1., "body={body:?}, left={left}");
        let delta = meta.1 - body.1;
        assert!((delta - expected).abs() < 1., "case {n}: {delta}");
    }
}

#[test]
fn calls_title_offset_lands_on_physical_pixels() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.set(view.slot("mainTab").unwrap(), Value::string("calls"));
    for (i, scale) in [1., 1.25, 1.5, 1.75, 2.].into_iter().enumerate() {
        let now = i as f64;
        view.resize(1100., 750., scale);
        view.set(view.slot("backingScale").unwrap(), Value::Double(scale));
        view.update(now);
        let items = view.items();
        let title = view.layout().unwrap().framed().iter().copied().find(|&item| {
            items.value_of(view.document(), item, PropKey::Id).as_ref().and_then(Value::as_str)
                == Some("callsTitle")
        }).unwrap();
        let corners = view.corners(items.id(title), now).unwrap();
        let (x, y) = corners[0];
        assert!((x * scale).fract().abs() < 0.001 && (y * scale).fract().abs() < 0.001, "{scale}: {corners:?}");
    }
}

#[test]
fn bottom_tabs_preserve_navigation_and_drafts() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(400., 720., 1.);
    view.set(view.slot("hasTextFields").unwrap(), Value::Bool(true));
    view.update(0.);
    assert!(view.tap("tabs.item.contacts"));
    view.update(1.);
    assert_eq!(state(&view, "mainTab"), &Value::string("contacts"));
    assert!(!view.tap("contact-1"));
    assert!(view.tap("contact-2"));
    view.update(2.);
    assert_eq!(state(&view, "selected"), &Value::Int(2));
    assert!(!view.tap("tabs.item.calls"));
    view.set(view.slot("draft").unwrap(), Value::string("draft"));
    assert!(view.tap("back"));
    view.update(3.);
    assert!(view.tap("tabs.item.calls"));
    view.update(4.);
    assert_eq!(state(&view, "mainTab"), &Value::string("calls"));
    assert!(!view.tap("contact-2"));
    view.resize(1100., 750., 1.);
    view.update(5.);
    assert!(view.tap("tabs.item.settings"));
    view.set(view.slot("themeAction").unwrap(), Value::string("Dark"));
    view.set(view.slot("settingsQuery").unwrap(), Value::string("ОФОРМ"));
    view.update(5.5);
    assert!(!view.tap("settings.general"));
    assert!(view.tap("settings.appearance"));
    view.update(5.75);
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| {
        matches!(event, loom_page::view::Event::Named { name, .. } if &*name == "toggleTheme")
    }));
    assert!(view.tap("tabs.item.chats"));
    view.update(6.);
    assert!(view.tap("chat-2"));
    view.update(7.);
    assert_eq!(state(&view, "draft"), &Value::string("draft"));
}

#[test]
fn pending_photo_uses_only_the_matching_preview_in_history() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut v = View::new(Arc::new(Logic::prepare(&doc)), doc);
    v.set_theme(chat_theme());
    v.resize(1100., 800., 1.);
    v.update(0.);
    assert!(v.send("connected", &[]));
    for key in ["hasTextFields", "messaging", "canAttach", "windowActive", "detail"] {
        v.set(v.slot(key).unwrap(), Value::Bool(true));
    }
    let chat = record(&[
        ("id", Value::Int(123)), ("writable", Value::Bool(true)),
        ("name", Value::string("Test")), ("canSendAttachments", Value::Bool(true)),
        ("canSendPhotos", Value::Bool(true)),
    ]);
    v.set(v.slot("chats").unwrap(), Value::list(vec![chat]));
    for key in ["selected", "historyChat"] { v.set(v.slot(key).unwrap(), Value::Int(123)); }
    v.update(1.);
    assert!(v.send("stageAttachment", &[Value::Int(123), Value::Int(7),
        Value::string("test.png"), Value::string("stage:7"), Value::string("photo")]));
    v.update(2.);
    assert_ne!(state(&v, "staged"), &Value::Null);
    let pending = "messageSendingStatePending";
    let mut pending_edges = vec![];
    for (i, (token, mine, sending, width, still, expected)) in [
        (7, true, pending, 800, 0, "stage:7"),
        (8, true, pending, 800, 0, ""),
        (7, false, pending, 800, 0, ""),
        (7, true, "", 800, 0, ""),
        (7, true, pending, 0, 0, ""),
        (0, false, "", 800, 42, "still:42"),
        (0, false, "", 800, 42, "ready:42"),
        (7, true, pending, 800, 0, "stage:7"),
        (0, true, "", 800, 42, "ready:42"),
    ].into_iter().enumerate() {
        if expected == "ready:42" {
            v.set(v.slot("readyStills").unwrap(), Value::list(vec![Value::Int(42)]));
        }
        let caption = if i == 7 { "Caption" } else { "" };
        v.set(v.slot("draft").unwrap(), Value::string("Next draft"));
        let row = record(&[
            ("id", Value::Int(901)), ("mine", Value::Bool(mine)),
            ("kind", Value::string("photo")), ("text", Value::string("Фото")),
            ("sending", Value::string(sending)), ("uploadToken", Value::Int(token)),
            ("uploadCaption", Value::string(caption)),
            ("uploadWidth", Value::Int(width)), ("uploadHeight", Value::Int(400)),
            ("still", Value::Int(still)), ("mw", Value::Int(if still > 0 { 800 } else { 0 })),
            ("mh", Value::Int(if still > 0 { 400 } else { 0 })),
            ("at", Value::string("11:30")), ("timeWidth", Value::Int(29)),
            ("stampHeight", Value::Int(15)), ("textWidth", Value::Int(60)),
            ("textHeight", Value::Int(16)), ("lastWidth", Value::Int(60)),
        ]);
        assert!(v.send("historyLoaded", &[Value::Int(123), Value::list(vec![row])]));
        let time = 3. + i as f64;
        v.update(time);
        v.update(time + 0.5);
        let mut images = vec![];
        let mut texts = vec![];
        let mut stack = vec![v.items().root()];
        while let Some(it) = stack.pop() {
            stack.extend(v.items().children(it));
            let prop = |key| v.items().value_of(v.document(), it, key);
            if let Some([Value::Record(span)]) = prop(PropKey::Spans).as_ref().and_then(Value::as_list) {
                if let Some(text) = span.get("text").and_then(Value::as_str) {
                    texts.push(text.to_owned());
                }
            }
            if let Some(key) = prop(PropKey::Image).as_ref().and_then(Value::as_str) {
                if !["stage:", "still:", "ready:"].iter().any(|p| key.starts_with(p)) { continue; }
                let c = v.corners(v.items().id(it), time + 0.5).unwrap();
                let w = c[1].0 - c[0].0;
                if w <= 64.1 { continue; } // Composer tile.
                let h = c.iter().map(|p| p.1 - c[0].1).fold(0., f64::max);
                assert!((w - 2. * h).abs() < 3., "case {i}: {w} x {h}");
                if key == "stage:7" {
                    pending_edges.push((c[0].0, c[1].0));
                } else if mine && key == "ready:42" {
                    assert_eq!(pending_edges.len(), 2);
                    for &(left, right) in &pending_edges {
                        assert!((left - c[0].0).abs() < 1. && (right - c[1].0).abs() < 1.,
                            "pending {left}..{right}, uploaded {}..{}", c[0].0, c[1].0);
                    }
                }
                images.push(key.to_owned());
            }
        }
        assert_eq!(images, if expected.is_empty() { vec![] } else { vec![expected] }, "case {i}");
        if expected == "stage:7" {
            assert!(!texts.iter().any(|s| s == "Фото"));
            assert!(!texts.iter().any(|s| s == "Next draft"));
            if !caption.is_empty() { assert!(texts.iter().any(|s| s == caption)); }
        }
    }
}

#[test]
fn live_attachment_menu_and_explicit_send() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut v = View::new(Arc::new(Logic::prepare(&doc)), doc);
    v.set_theme(chat_theme());
    v.resize(900., 720., 1.);
    v.update(0.);
    assert!(v.send("connected", &[]));
    for key in ["hasTextFields", "messaging", "canAttach", "windowActive", "detail"] {
        v.set(v.slot(key).unwrap(), Value::Bool(true));
    }
    let row = record(&[
        ("id", Value::Int(123)), ("writable", Value::Bool(true)), ("name", Value::string("Test")),
        ("canSendAttachments", Value::Bool(true)), ("canSendPhotos", Value::Bool(true)),
        ("canSendDocuments", Value::Bool(true)), ("canSendAudio", Value::Bool(true)),
    ]);
    v.set(v.slot("chats").unwrap(), Value::list(vec![row]));
    for key in ["selected", "historyChat"] { v.set(v.slot(key).unwrap(), Value::Int(123)); }
    v.update(1.);
    v.update(2.);
    assert!(v.tap("attach"));
    v.update(3.);
    v.update(4.);
    assert_eq!(state(&v,"attachmentMenuOpen"), &Value::Bool(true));
    let mut stack = vec![v.items().root()];
    let panel = loop {
        let it = stack.pop().expect("menu missing");
        let items = v.items();
        if items.value_of(v.document(), it, PropKey::Id).as_ref().and_then(Value::as_str) == Some("attachment.menu") {
            break items.id(it);
        }
        stack.extend(items.children(it));
    };
    let (x,y) = v.corners(panel, 4.).unwrap()[0];
    let right = v.corners(panel, 4.).unwrap()[1].0;
    assert!((right - x - 100.).abs() < 1., "menu width: {}", right - x);
    let anchor = state(&v, "attachmentGeometry").as_record().unwrap();
    assert!((y + 122. - anchor.get("rootY").unwrap().as_finite_double().unwrap()).abs() < 1.);
    assert!((x - anchor.get("rootX").unwrap().as_finite_double().unwrap()).abs() < 1.);
    use loom_page::pointer::{Pointer, MOVE, DOWN, UP};
    for (time, action) in [(4.1,MOVE),(4.2,DOWN),(4.3,UP)] {
        v.pointer(&Pointer{x:x+35., y:y+47., clicks:1, action, time, ..Default::default()});
        v.update(time);
        if action == MOVE { assert_eq!(state(&v,"attachmentHovered"), &Value::Int(1)); }
    }
    assert!(std::iter::from_fn(||v.next_event()).any(|e|matches!(e,loom_page::view::Event::Named{name,args}
        if &*name=="menuPick" && args==[Value::Int(1)])));
    for (key, index) in [("up",3),("down",0),("down",1)] {
        assert!(v.send("attachmentKey",&[Value::string(key)]));
        assert_eq!(state(&v,"attachmentSelected"), &Value::Int(index));
    }
    assert!(v.send("attachmentPick",&[Value::Int(1)]));
    assert!(std::iter::from_fn(||v.next_event()).any(|e|matches!(e,loom_page::view::Event::Named{name,args}
        if &*name=="chooseAttachment" && args==[Value::Int(123),Value::string("files")])));
    let stage = |id| [Value::Int(id),Value::Int(7),Value::string("test.pdf"),Value::string(""),Value::string("document")];
    assert!(v.send("stageAttachment",&stage(124)));
    assert_eq!(state(&v,"staged"), &Value::Null);
    assert!(v.send("stageAttachment",&stage(123)));
    v.update(5.);
    assert_ne!(state(&v,"staged"), &Value::Null);
    assert_eq!(state(&v,"pendingTicket"), &Value::Int(0));
    assert!(v.tap("send"));
    assert!(std::iter::from_fn(||v.next_event()).any(|e|matches!(e,loom_page::view::Event::Named{name,args}
        if &*name=="sendAttachment" && args==[Value::Int(123),Value::Int(7),Value::string(""),Value::Int(0),Value::Int(1)])));
    assert!(v.send("sent",&[Value::Int(123),Value::Int(1),Value::Bool(false)]));
    v.update(6.);
    assert_ne!(state(&v,"staged"), &Value::Null);
    let caption = Value::string("Caption 📷");
    v.set(v.slot("draft").unwrap(), caption.clone());
    v.update(6.1);
    assert!(v.tap("send"));
    assert!(v.send("sent",&[Value::Int(123),Value::Int(2),Value::Bool(false)]));
    v.update(6.2);
    assert_eq!(state(&v,"draft"), &caption);
    assert_ne!(state(&v,"staged"), &Value::Null);
    assert!(v.tap("send"));
    assert!(v.send("sent",&[Value::Int(123),Value::Int(3),Value::Bool(true)]));
    assert_eq!(state(&v,"draft"), &Value::string(""));
    assert_eq!(state(&v,"staged"), &Value::Null);
    v.update(7.);
    assert!(v.tap("attach"));
    v.update(8.);
    assert!(v.tap("attachment.dismiss"));
    assert_eq!(state(&v, "attachmentMenuOpen"), &Value::Bool(false));
    v.update(9.);
    assert!(v.tap("attach"));
    v.update(10.);
    v.set(v.slot("windowActive").unwrap(), Value::Bool(false));
    assert!(v.send("attachmentKey", &[Value::string("close")]));
    v.update(11.);
    assert_eq!(state(&v, "attachmentMenuOpen"), &Value::Bool(false));
    v.set(v.slot("windowActive").unwrap(), Value::Bool(true));
    assert!(v.send("stageAttachment",&stage(123)));
    v.update(12.);
    assert!(v.tap("remove.file"));
    assert_eq!(state(&v, "staged"), &Value::Null);
}

#[test]
fn escape_closes_attachment_menu_before_other_chat_actions() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(400., 720., 1.);
    view.update(0.);
    for (name, value) in [
        ("detail", Value::Bool(true)),
        ("attachmentMenuOpen", Value::Bool(true)),
        ("attachmentHovered", Value::Int(1)),
        ("attachmentSelected", Value::Int(2)),
        ("jumpTarget", Value::Int(42)),
        ("replying", Value::Int(17)),
        ("query", Value::string("fixture")),
    ] {
        view.set(view.slot(name).unwrap(), value);
    }
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(42));
    assert!(view.send("key", &[Value::string("escape")]));
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(42));
    view.update(0.1);
    assert_eq!(state(&view, "attachmentMenuOpen"), &Value::Bool(false));
    for name in ["attachmentHovered", "attachmentSelected"] {
        assert_eq!(state(&view, name), &Value::Int(-1));
    }
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(42));
    assert!(view.send("key", &[Value::string("escape")]));
    view.update(0.2);
    assert_eq!(state(&view, "jumpTarget"), &Value::Int(0));
    assert_eq!(state(&view, "replying"), &Value::Int(17));
    assert_eq!(state(&view, "query"), &Value::string("fixture"));
    assert_eq!(state(&view, "detail"), &Value::Bool(true));
}

#[test]
fn attachment_anchor_tracks_the_button_across_layouts() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    for key in ["detail", "hasTextFields"] {
        view.set(view.slot(key).unwrap(), Value::Bool(true));
    }
    let mut positions = Vec::new();
    for (i, (width, scale)) in [(400., 1.), (1100., 1.25), (840., 1.5), (400., 2.)].into_iter().enumerate() {
        let now = i as f64;
        view.resize(width, 720., scale);
        view.set(view.slot("backingScale").unwrap(), Value::Double(scale));
        view.update(now);
        view.update(now + 0.5);
        let mut stack = vec![view.items().root()];
        let id = loop {
            let it = stack.pop().expect("missing attachment button");
            let items = view.items();
            if items.value_of(view.document(), it, PropKey::Id).as_ref().and_then(Value::as_str) == Some("attach") {
                break items.id(it);
            }
            stack.extend(items.children(it));
        };
        let corners = view.corners(id, now + 0.5).unwrap();
        let geometry = state(&view, "attachmentGeometry").as_record().unwrap();
        let get = |key| geometry.get(key).unwrap().as_finite_double().unwrap();
        assert_eq!((get("width"), get("height")), (40., 40.));
        assert!((get("rootX") - corners[0].0).abs() < 1.);
        assert!((get("rootY") - corners[0].1).abs() < 1.);
        positions.push(get("rootX"));
    }
    assert!(positions[1] > positions[0]);
    assert!((positions[3] - positions[0]).abs() < 1.);
}

#[test]
fn picked_file_stays_in_the_intended_chat() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(1100., 750., 1.);
    view.set(view.slot("hasTextFields").unwrap(), Value::Bool(true));
    view.set(view.slot("canAttach").unwrap(), Value::Bool(true));
    view.update(0.);
    assert!(view.tap("attach"));
    assert!(view.tap("chat-1"));
    view.update(2.);
    assert!(view.send("pickedFile", &[Value::Int(0), Value::string("sample.txt")]));
    view.update(3.);
    assert!(!view.tap("remove.file"));
    assert!(view.tap("chat-0"));
    view.update(4.);
    assert!(view.tap("remove.file"));
    view.update(5.);
    assert!(!view.tap("remove.file"));
}

#[test]
fn history_motion_distinguishes_appends_reads_and_pagination() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(1100., 720., 1.);
    view.update(0.);
    assert!(view.send("connected", &[]));
    let directory = |v: &mut View, outbox| {
        let rows = Value::list(vec![record(&[
            ("id", Value::Int(11)), ("name", Value::string("Chat")),
            ("outbox", Value::Int(outbox)), ("unread", Value::Int(0)),
            ("messages", Value::list(vec![])),
        ])]);
        assert!(v.send("directory", &[Value::list(vec![]), Value::Int(0), rows, Value::Int(0)]));
    };
    directory(&mut view, 0);
    view.update(1.);
    assert!(view.tap("chat-11"));
    view.update(2.);
    let load = |v: &mut View, ids: &[i64], now| {
        let rows = Value::list(ids.iter().map(|&id| record(&[
            ("id", Value::Int(id)), ("mine", Value::Bool(true)),
            ("text", Value::string("Example")), ("sending", Value::string("")),
            ("at", Value::string("11:30")), ("timeWidth", Value::Int(29)),
            ("stampHeight", Value::Int(15)),
        ])).collect());
        assert!(v.send("historyLoaded", &[Value::Int(11), rows]));
        v.update(now);
    };
    let motion = |v: &View| {
        let mut stack = vec![v.items().root()];
        let mut counts = (0, 0);
        while let Some(it) = stack.pop() {
            stack.extend(v.items().children(it));
            counts.0 += v.animations().runs(it).iter().filter(|r| r.property == loom_page::transition::FADE).count();
            counts.1 += v.animations().tracks(it).iter().filter(|t| t.property == loom_page::motion::SCALE).count();
        }
        counts
    };
    load(&mut view, &[2], 2.01);
    view.update(3.);
    assert_eq!(motion(&view), (0, 0));
    load(&mut view, &[1, 2], 3.01);
    assert_eq!(motion(&view), (0, 0));
    load(&mut view, &[1, 2, 3], 3.02);
    assert_eq!(motion(&view), (1, 0));
    view.update(4.);
    directory(&mut view, 2);
    view.update(4.01);
    assert!(motion(&view).1 > 0);
    view.update(5.);
    load(&mut view, &[1, 2, 3], 5.01);
    assert_eq!(motion(&view), (0, 0));
}

#[test]
fn chat_motion_respects_windows_and_does_not_restart_on_each_keystroke() {
    use loom_page::{motion::OFFSET, transition::FADE};
    fn item(view: &View, name: &str) -> u32 {
        let items = view.items();
        let mut stack = vec![items.root()];
        while let Some(it) = stack.pop() {
            if items.value_of(view.document(), it, PropKey::Id).as_ref().and_then(Value::as_str) == Some(name) {
                return it;
            }
            stack.extend(items.children(it));
        }
        panic!("missing {name}")
    }

    for reduced in [false, true] {
        let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
        let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
        let mut theme = chat_theme();
        theme.less_motion = reduced;
        view.set_theme(theme);
        view.resize(1100., 720., 1.);
        view.set(view.slot("hasTextFields").unwrap(), Value::Bool(true));
        view.update(0.);
        let fading = |v: &View, name| v.animations().runs(item(v, name)).iter().any(|r| r.property == FADE);
        let flight = |v: &View| v.animations().tracks(item(v, "composer.icon.send"))
            .iter().find(|t| t.property == OFFSET).map(|t| t.id);
        let draft = view.slot("draft").unwrap();
        view.set(draft, Value::string("a"));
        view.update(1.);
        assert_eq!(fading(&view, "send"), !reduced);
        let first = flight(&view);
        assert_eq!(first.is_some(), !reduced);
        view.set(draft, Value::string("ab"));
        view.update(1.05);
        assert_eq!(flight(&view), first);
        view.set(draft, Value::string(""));
        view.update(1.06);
        assert_eq!(fading(&view, "voice"), !reduced);
        assert!(!view.tap("send"));
        view.set(draft, Value::string("again"));
        view.update(1.07);
        assert_eq!(flight(&view).is_some(), !reduced);
        assert!(view.tap("chat-1"));
        view.update(1.2);
        assert!(view.tap("chat-0"));
        view.update(1.3);
        assert_eq!(flight(&view), None);
        assert!(!fading(&view, "send"));
        assert!(view.tap("tabs.item.contacts"));
        view.update(2.);
        assert_eq!(fading(&view, "contacts"), !reduced);
        view.update(3.);
        assert!(!fading(&view, "contacts"));
    }
}

#[test]
fn group_count_stays_inside_the_narrow_header() {
    use loom_page::drawing::{Look, Text};
    use loom_page::host::{Format, Host};
    use loom_page::layout::TextSize;

    // NoHost reports zero width for every label. Exercise the width constraint
    // with an intentionally long single line instead of testing font metrics.
    struct WideText;
    impl Host for WideText {
        fn subscribe(&mut self, _: u64, _: u32, _: &[Value]) -> Option<Value> { None }
        fn unsubscribe(&mut self, _: u64) {}
        fn call(&mut self, _: u32, _: &[Value]) -> Value { Value::Null }
        fn string(&mut self, _: &str, _: &[Value]) -> Option<std::rc::Rc<str>> { None }
        fn format(&mut self, _: Format, _: &[Value]) -> Option<Value> { None }
        fn locale(&mut self) {}
        fn read_rows(&mut self, _: u64, _: u64, _: u64) -> Vec<Value> { vec![] }
        fn measure_text(&mut self, _: &Text, width: f64) -> TextSize {
            TextSize { width: width.min(300.), height: 16., lines: 1, ..Default::default() }
        }
        fn measure(&mut self, _: &Look, _: f64, _: f64) -> Option<(f64, f64)> { None }
    }
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::with_host(Arc::new(Logic::prepare(&doc)), doc, Box::new(WideText));
    view.set_theme(chat_theme());
    view.resize(400., 720., 1.);
    view.update(0.);
    assert!(view.send("connected", &[]));
    let rows = Value::list(vec![record(&[
        ("id", Value::Int(-7)), ("name", Value::string("Группа")),
        ("initials", Value::string("Г")), ("tint", Value::string("#4097c9")),
        ("status", Value::string("199999 участников")), ("messages", Value::list(vec![])),
    ])]);
    assert!(view.send("directory", &[Value::list(vec![]), Value::Int(0), rows, Value::Int(0)]));
    view.set(view.slot("selected").unwrap(), Value::Int(-7));
    view.set(view.slot("detail").unwrap(), Value::Bool(true));
    assert!(view.send("headerMeasure", &[Value::Int(-7), Value::Int(60), Value::Int(140)]));
    for (i, scale) in [1., 1.25, 1.5, 2.].into_iter().enumerate() {
        let now = i as f64 + 1.;
        view.resize(400., 720., scale);
        view.update(now);
        let mut bounds = |name| {
            let items = view.items();
            let mut stack = vec![items.root()];
            while let Some(it) = stack.pop() {
                if items.value_of(view.document(), it, PropKey::Id).as_ref().and_then(Value::as_str)
                    == Some(name) {
                    return view.corners(items.id(it), now).unwrap();
                }
                stack.extend(items.children(it));
            }
            panic!("missing {name} at {scale}")
        };
        let header = bounds("chat-header");
        let status = bounds("chat.status");
        assert!(status[1].0 > status[0].0, "{status:?}");
        assert!(status[0].0 >= header[0].0 && status[1].0 <= header[1].0);
    }
}

#[test]
fn chat_header_clears_window_buttons() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.set(view.slot("detail").unwrap(), Value::Bool(true));
    view.set(view.slot("captionHeight").unwrap(), Value::Int(32));
    view.set(view.slot("captionRight").unwrap(), Value::Int(138));
    for (i, width) in [400., 680., 742., 840., 1100.].into_iter().enumerate() {
        let now = i as f64;
        view.resize(width, 720., 1.25);
        view.update(now);
        let items = view.items();
        let header = view.layout().unwrap().framed().iter().copied().find(|&item| {
            items.value_of(view.document(), item, PropKey::Id).as_ref().and_then(Value::as_str)
                == Some("chat-header")
        }).unwrap();
        let corners = view.corners(items.id(header), now).unwrap();
        assert!(corners.iter().all(|&(x, y)| x <= width - 138. || y >= 32.), "{width}: {corners:?}");
    }
}

#[test]
fn local_conversation_survives_search_navigation_and_resize() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(chat_theme());
    view.resize(400.0, 720.0, 1.0);
    view.set(view.slot("hasTextFields").unwrap(), Value::Bool(true));
    view.update(0.0);
    assert!(view.tap("folder.unread"));
    view.update(1.0);
    assert!(!view.tap("chat-0"));
    assert!(view.tap("chat-1"));
    view.update(2.0);
    assert_eq!(state(&view, "selected"), &Value::Int(1));
    view.set(view.slot("draft").unwrap(), Value::string("Черновик"));
    view.update(3.0);
    assert!(view.tap("back"));
    view.update(4.0);
    assert!(!view.tap("chat-1"));
    assert!(view.tap("folder.groups"));
    view.update(4.5);
    assert_eq!(state(&view, "folder"), &Value::Int(1));
    assert!(!view.tap("chat-0"));
    assert!(view.tap("folder.all"));
    view.set(view.slot("query").unwrap(), Value::string("АННА"));
    view.update(5.0);
    assert!(!view.tap("chat-2"));
    assert!(view.tap("chat-0"));
    view.update(6.0);
    assert_eq!(state(&view, "draft"), &Value::string(""));
    view.resize(1000.0, 720.0, 1.25);
    view.set(view.slot("query").unwrap(), Value::string(""));
    view.update(7.0);
    assert!(view.tap("chat-1"));
    view.update(8.0);
    assert_eq!(state(&view, "draft"), &Value::string("Черновик"));
    assert!(view.tap("send"));
    view.update(9.0);
    assert_eq!(state(&view, "draft"), &Value::string(""));
    assert!(!view.tap("send"));
    view.update(10.0);
    let chat = &state(&view, "chats").as_list().unwrap()[1];
    let messages = chat.as_record().unwrap().get("messages").unwrap().as_list().unwrap();
    assert_eq!(messages.len(), 3);
    assert_eq!(messages[2].as_record().unwrap().get("text"), Some(&Value::string("Черновик")));
}
