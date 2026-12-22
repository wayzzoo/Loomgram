use loom_page::Value;
use loom_page::look::Theme;
use loom_page::view::{Logic, View};
use std::sync::Arc;

fn state<'a>(view: &'a View, name: &str) -> &'a Value {
    &view.slots()[view.slot(name).unwrap()]
}

#[test]
fn local_conversation_survives_search_navigation_and_resize() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/chats.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(Theme::default());
    view.resize(400.0, 720.0, 1.0);
    view.set(view.slot("hasTextFields").unwrap(), Value::Bool(true));
    view.set(view.slot("hasGlass").unwrap(), Value::Bool(true));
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
    assert!(view.tap("send"));
    view.update(10.0);
    let chat = &state(&view, "chats").as_list().unwrap()[1];
    let messages = chat.as_record().unwrap().get("messages").unwrap().as_list().unwrap();
    assert_eq!(messages.len(), 3);
    assert_eq!(messages[2].as_record().unwrap().get("text"), Some(&Value::string("Черновик")));
}
