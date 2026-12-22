use loom_page::look::Theme;
use loom_page::view::{Event, Logic, View};
use loom_page::Value;
use std::sync::Arc;

#[test]
fn qr_and_password_are_separate_and_submission_clears_the_field() {
    let doc = loom_page::file::read(include_bytes!("../artifacts/auth.loomp")).unwrap();
    let mut view = View::new(Arc::new(Logic::prepare(&doc)), doc);
    view.set_theme(Theme::default());
    view.resize(540., 650., 1.);
    let stage = view.slot("stage").unwrap();
    let secret = view.slot("secret").unwrap();
    let locked = view.slot("locked").unwrap();
    view.update(0.);
    view.set(stage, Value::string("displayToken"));
    view.update(1.);
    assert!(!view.tap("next"));
    assert!(!view.tap("cancel"));
    view.set(stage, Value::string("passwordEntry"));
    view.update(2.);
    assert!(view.tap("reveal"));
    view.set(secret, Value::string("fixture"));
    view.update(3.);
    assert!(view.tap("next"));
    view.update(4.);
    assert_eq!(view.slots()[secret], Value::string(""));
    assert_eq!(view.slots()[locked], Value::Bool(true));
    assert_eq!(view.slots()[view.slot("revealed").unwrap()], Value::Bool(false));
    assert!(std::iter::from_fn(|| view.next_event()).any(|event| {
        matches!(event, Event::Named { name, .. } if &*name == "submitPassword")
    }));
}
