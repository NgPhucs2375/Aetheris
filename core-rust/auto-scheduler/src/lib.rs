use serde::{Deserialize, Serialize};

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct TaskInput {
    pub id: String,
    pub estimated_minutes: i64,
    pub priority: i32,
    #[serde(default)]
    pub deadline_ms: Option<i64>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct BlockInput {
    pub id: String,
    pub start_ms: i64,
    pub end_ms: i64,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Assignment {
    pub task_id: String,
    pub block_id: String,
    pub start_ms: i64,
    pub end_ms: i64,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ScheduleResult {
    pub assignments: Vec<Assignment>,
    pub unassigned: Vec<String>,
}

const MS_PER_MINUTE: i64 = 60_000;
const NODE_LIMIT: u32 = 10_000;

fn task_duration_ms(task: &TaskInput) -> Option<i64> {
    if task.estimated_minutes <= 0 {
        return None;
    }
    task.estimated_minutes.checked_mul(MS_PER_MINUTE)
}

pub fn schedule(tasks: &[TaskInput], blocks: &[BlockInput]) -> ScheduleResult {
    let mut unassigned = Vec::new();
    let mut order: Vec<&TaskInput> = Vec::new();
    for task in tasks {
        if task_duration_ms(task).is_some() {
            order.push(task);
        } else {
            unassigned.push(task.id.clone());
        }
    }

    order.sort_by(|a, b| {
        a.deadline_ms
            .unwrap_or(i64::MAX)
            .cmp(&b.deadline_ms.unwrap_or(i64::MAX))
            .then_with(|| b.priority.cmp(&a.priority))
            .then_with(|| a.id.cmp(&b.id))
    });

    let mut ordered_blocks: Vec<&BlockInput> = blocks
        .iter()
        .filter(|b| b.end_ms > b.start_ms)
        .collect();
    ordered_blocks.sort_by(|a, b| (a.start_ms, &a.id).cmp(&(b.start_ms, &b.id)));

    let mut cursors: Vec<i64> = ordered_blocks.iter().map(|b| b.start_ms).collect();
    let mut picks: Vec<Option<usize>> = vec![None; order.len()];
    let mut budget = NODE_LIMIT;

    let complete = place_all(0, &order, &ordered_blocks, &mut cursors, &mut picks, &mut budget);

    if !complete {
        // Fall back to the greedy prefix so the caller still gets partial value.
        cursors = ordered_blocks.iter().map(|b| b.start_ms).collect();
        picks = vec![None; order.len()];
        for (i, task) in order.iter().enumerate() {
            let Some(duration) = task_duration_ms(task) else {
                continue;
            };
            for (block_index, block) in ordered_blocks.iter().enumerate() {
                let fits = block
                    .end_ms
                    .checked_sub(cursors[block_index])
                    .is_some_and(|rem| rem >= duration);
                if fits {
                    if let Some(next_cursor) = cursors[block_index].checked_add(duration) {
                        cursors[block_index] = next_cursor;
                        picks[i] = Some(block_index);
                        break;
                    }
                }
            }
        }
    }

    let mut replay: Vec<i64> = ordered_blocks.iter().map(|b| b.start_ms).collect();
    let mut assignments = Vec::new();

    for (i, task) in order.iter().enumerate() {
        match picks[i] {
            Some(block_index) => {
                let Some(duration) = task_duration_ms(task) else {
                    unassigned.push(task.id.clone());
                    continue;
                };
                let start_ms = replay[block_index];
                let Some(end_ms) = start_ms.checked_add(duration) else {
                    unassigned.push(task.id.clone());
                    continue;
                };
                replay[block_index] = end_ms;
                assignments.push(Assignment {
                    task_id: task.id.clone(),
                    block_id: ordered_blocks[block_index].id.clone(),
                    start_ms,
                    end_ms,
                });
            }
            None => unassigned.push(task.id.clone()),
        }
    }

    ScheduleResult { assignments, unassigned }
}

fn place_all(
    index: usize,
    order: &[&TaskInput],
    blocks: &[&BlockInput],
    cursors: &mut [i64],
    picks: &mut [Option<usize>],
    budget: &mut u32,
) -> bool {
    if index == order.len() {
        return true;
    }
    if *budget == 0 {
        return false;
    }
    *budget -= 1;

    let Some(duration) = task_duration_ms(order[index]) else {
        return false;
    };
    for (block_index, block) in blocks.iter().enumerate() {
        let fits = block
            .end_ms
            .checked_sub(cursors[block_index])
            .is_some_and(|rem| rem >= duration);
        if !fits {
            continue;
        }
        let Some(next_cursor) = cursors[block_index].checked_add(duration) else {
            continue;
        };
        let prev_cursor = cursors[block_index];
        cursors[block_index] = next_cursor;
        picks[index] = Some(block_index);
        if place_all(index + 1, order, blocks, cursors, picks, budget) {
            return true;
        }
        picks[index] = None;
        cursors[block_index] = prev_cursor;
    }
    false
}

#[cfg(test)]
mod tests {
    use super::*;

    const MIN: i64 = 60_000;

    fn task(id: &str, minutes: i64, priority: i32, deadline: Option<i64>) -> TaskInput {
        TaskInput { id: id.into(), estimated_minutes: minutes, priority, deadline_ms: deadline }
    }

    fn block(id: &str, start_min: i64, end_min: i64) -> BlockInput {
        BlockInput { id: id.into(), start_ms: start_min * MIN, end_ms: end_min * MIN }
    }

    #[test]
    fn tasks_fill_block_by_earliest_deadline() {
        let tasks = vec![
            task("low", 60, 1, None),
            task("soon", 60, 2, Some(1_000)),
        ];
        let blocks = vec![block("b1", 0, 120)];
        let result = schedule(&tasks, &blocks);

        assert!(result.unassigned.is_empty());
        assert_eq!(result.assignments[0].task_id, "soon");
        assert_eq!(result.assignments[0].start_ms, 0);
        assert_eq!(result.assignments[1].task_id, "low");
        assert_eq!(result.assignments[1].start_ms, 60 * MIN);
    }

    #[test]
    fn task_longer_than_every_block_is_unassigned() {
        let tasks = vec![task("big", 90, 3, None)];
        let blocks = vec![block("b1", 0, 60)];
        let result = schedule(&tasks, &blocks);

        assert!(result.assignments.is_empty());
        assert_eq!(result.unassigned, vec!["big".to_string()]);
    }

    #[test]
    fn assignments_stay_inside_block_bounds() {
        let tasks = vec![task("t", 40, 1, None)];
        let blocks = vec![block("b1", 0, 60)];
        let result = schedule(&tasks, &blocks);

        let a = &result.assignments[0];
        assert_eq!(a.start_ms, 0);
        assert_eq!(a.end_ms, 40 * MIN);
        assert!(a.end_ms <= blocks[0].end_ms);
    }

    #[test]
    fn overflows_to_next_block_when_first_is_full() {
        let tasks = vec![task("a", 60, 1, Some(10)), task("b", 60, 1, Some(20))];
        let blocks = vec![block("b1", 0, 60), block("b2", 120, 180)];
        let result = schedule(&tasks, &blocks);

        assert!(result.unassigned.is_empty());
        assert_eq!(result.assignments[0].block_id, "b1");
        assert_eq!(result.assignments[1].block_id, "b2");
        assert_eq!(result.assignments[1].start_ms, 120 * MIN);
    }

    #[test]
    fn higher_priority_wins_tie_on_deadline() {
        let tasks = vec![task("p1", 30, 1, Some(500)), task("p4", 30, 4, Some(500))];
        let blocks = vec![block("b1", 0, 60)];
        let result = schedule(&tasks, &blocks);

        assert_eq!(result.assignments[0].task_id, "p4");
        assert_eq!(result.assignments[1].task_id, "p1");
    }
}
