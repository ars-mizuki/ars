#[path = "../../crates/core/src/dock/layout.rs"]
mod dock;
use std::{hint::black_box, time::Instant};
fn main() {
    let slots = vec![dock::Slot::Item; 24];
    let m = dock::Metrics::new(48., 1.);
    let mut out = dock::layout(&slots, None, 1920., &m);
    let mut runs = Vec::new();
    for _ in 0..11 {
        let start = Instant::now();
        for i in 0..200000 {
            let x = black_box((i % 1920) as f32);
            #[cfg(before)]
            {
                out = dock::layout(&slots, Some(x), 1920., &m);
            }
            #[cfg(not(before))]
            dock::layout_into(&slots, Some(x), 1920., &m, &mut out);
            black_box(&out);
        }
        runs.push(start.elapsed().as_nanos() / 200000);
    }
    runs.sort();
    println!("{runs:?}");
}
