use super::*;
use std::{
    cell::{Cell, RefCell},
    fs,
    sync::atomic::{AtomicUsize, Ordering},
};

struct Rig(PathBuf);
impl Rig {
    fn new() -> Self {
        static NEXT: AtomicUsize = AtomicUsize::new(0);
        let path = std::env::temp_dir().join(format!(
            "mivol-master-{}-{}-{}",
            std::process::id(),
            std::time::SystemTime::now()
                .duration_since(std::time::UNIX_EPOCH)
                .unwrap()
                .as_nanos(),
            NEXT.fetch_add(1, Ordering::Relaxed)
        ));
        fs::create_dir(&path).unwrap();
        Self(path)
    }
    fn open(&self) -> Master {
        Master::new(self.0.join("levels.json"))
    }
}
impl Drop for Rig {
    fn drop(&mut self) {
        let _ = fs::remove_file(self.0.join("levels.json"));
        let _ = fs::remove_dir(&self.0);
    }
}
struct Session {
    levels: RefCell<Vec<f32>>,
    writes: Cell<usize>,
    fail: Cell<bool>,
}
impl Session {
    fn new(base: &[f32]) -> Self {
        Self {
            levels: RefCell::new(base.to_vec()),
            writes: Cell::new(0),
            fail: Cell::new(false),
        }
    }
    fn expect(&self, want: &[f32]) {
        let got = self.levels.borrow();
        assert_eq!(got.len(), want.len());
        assert!(
            got.iter().zip(want).all(|(a, b)| (a - b).abs() < 0.000001),
            "{got:?} / {want:?}"
        );
    }
}
impl ChannelVolume for Session {
    fn read(&self, buf: &mut [f32; 128]) -> Option<usize> {
        let v = self.levels.borrow();
        buf.get_mut(..v.len())?.copy_from_slice(&v);
        Some(v.len())
    }
    fn write(&self, v: &[f32]) -> bool {
        if self.fail.get() {
            return false;
        }
        self.writes.set(self.writes.get() + 1);
        self.levels.borrow_mut().copy_from_slice(v);
        true
    }
}
fn output(key: &str, base: &[f32]) -> HashMap<String, Session> {
    HashMap::from([(key.to_owned(), Session::new(base))])
}

#[test]
fn ten_output_switches_keep_gain_and_balance_without_repeated_writes() {
    let rig = Rig::new();
    let mut m = rig.open();
    let a = output("headphones\nplayer", &[0.5, 1.0]);
    let b = output("speakers\nplayer", &[0.3, 0.6]);
    assert!(m.apply(&a, 0.2));
    for n in 0..10 {
        m.follow(&HashMap::<String, Session>::new());
        m.follow(if n % 2 == 0 { &b } else { &a });
        assert_eq!(m.gain, 0.2);
        b["speakers\nplayer"].expect(&[0.06, 0.12]);
        a["headphones\nplayer"].expect(&[0.1, 0.2]);
    }
    assert_eq!(a["headphones\nplayer"].writes.get(), 1);
    assert_eq!(b["speakers\nplayer"].writes.get(), 1);
    m.restore(&a);
    a["headphones\nplayer"].expect(&[0.5, 1.0]);
    b["speakers\nplayer"].expect(&[0.06, 0.12]);
    m.follow(&b);
    b["speakers\nplayer"].expect(&[0.3, 0.6]);
    assert!(m.baseline.is_empty());
}
#[test]
fn silent_channels_and_late_sessions_survive_restart() {
    let rig = Rig::new();
    for count in [1, 2, 6, 8, 128] {
        let mut m = rig.open();
        let base: Vec<f32> = (0..count)
            .map(|i| if i % 2 == 0 { 0.75 } else { 0.0 })
            .collect();
        let a = output("app", &base);
        assert!(m.apply(&HashMap::<String, Session>::new(), 0.0));
        m.follow(&a);
        a["app"].expect(&vec![0.0; count]);
        assert!(m.save());
        let mut next = rig.open();
        next.follow(&a);
        assert_eq!(a["app"].writes.get(), 1);
        next.restore(&a);
        a["app"].expect(&base);
    }
}
#[test]
fn partial_failures_retry_and_external_edits_are_preserved() {
    let rig = Rig::new();
    let mut m = rig.open();
    let mut a = output("ok", &[0.5, 1.0]);
    a.insert("busy".into(), Session::new(&[1.0]));
    a["busy"].fail.set(true);
    assert!(m.apply(&a, 0.4));
    assert!(m.error && m.applied == 1);
    a["busy"].fail.set(false);
    m.follow(&a);
    assert!(!m.error && m.applied == 2);
    assert_eq!(a["ok"].writes.get(), 1);
    a["ok"].levels.replace(vec![0.21, 0.4]);
    m.restore(&a);
    assert!(m.error);
    a["busy"].expect(&[1.0]);
    a["ok"].expect(&[0.21, 0.4]);
}
#[test]
fn no_attenuation_before_checkpoint_and_no_overwrite_of_invalid_file() {
    let rig = Rig::new();
    let mut m = rig.open();
    let a = output("app", &[0.5]);
    let temp = m.file.with_extension("engine.tmp");
    fs::create_dir(&temp).unwrap();
    assert!(!m.apply(&a, 0.1));
    assert!(!m.apply(&a, 0.2));
    assert_eq!(a["app"].writes.get(), 0);
    fs::remove_dir(temp).unwrap();
    m.follow(&a);
    a["app"].expect(&[0.1]);
    fs::write(&m.file, b"incomplete").unwrap();
    let mut next = rig.open();
    assert!(!next.apply(&a, 1.0));
    next.restore(&a);
    a["app"].expect(&[0.1]);
    assert_eq!(fs::read(next.file).unwrap(), b"incomplete");
}
#[test]
fn invalid_volume_or_changed_channel_count_never_writes() {
    let rig = Rig::new();
    let mut m = rig.open();
    let a = output("app", &[1.0]);
    for invalid in [f32::NAN, -0.01, 1.01] {
        assert!(!m.apply(&a, invalid));
    }
    assert!(m.apply(&a, 0.0));
    a["app"].levels.replace(vec![0.00001]);
    m.restore(&a);
    a["app"].expect(&[0.00001]);
    a["app"].levels.replace(vec![0.0, 0.0]);
    assert!(!m.apply(&a, 0.5));
    assert_eq!(a["app"].writes.get(), 1);
}
