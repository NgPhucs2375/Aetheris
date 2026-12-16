use std::ffi::CString;
use std::os::raw::c_char;
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::ptr;

use auto_scheduler::{BlockInput, ScheduleResult, TaskInput};
use vault_crypto::{compress_encrypt, decrypt_decompress, derive_key, sha256_hex, KEY_LEN};

#[derive(serde::Deserialize)]
struct ScheduleRequest {
    tasks: Vec<TaskInput>,
    blocks: Vec<BlockInput>,
}

fn zeroize_bytes(buf: &mut [u8]) {
    for byte in buf.iter_mut() {
        unsafe {
            std::ptr::write_volatile(byte, 0);
        }
    }
    std::sync::atomic::compiler_fence(std::sync::atomic::Ordering::SeqCst);
}

unsafe fn input_slice<'a>(data: *const u8, len: usize) -> Option<&'a [u8]> {
    if len > isize::MAX as usize {
        return None;
    }
    if data.is_null() {
        return if len == 0 { Some(&[]) } else { None };
    }
    Some(std::slice::from_raw_parts(data, len))
}

fn c_string(value: String) -> *mut c_char {
    CString::new(value)
        .map(|c| c.into_raw())
        .unwrap_or(ptr::null_mut())
}

fn boxed_bytes(value: Vec<u8>, out_len: *mut usize) -> *mut u8 {
    if out_len.is_null() {
        return ptr::null_mut();
    }
    let boxed = value.into_boxed_slice();
    unsafe {
        *out_len = boxed.len();
    }
    Box::into_raw(boxed) as *mut u8
}

#[no_mangle]
pub extern "C" fn personal_core_version() -> *mut c_char {
    catch_unwind(|| c_string(env!("CARGO_PKG_VERSION").to_string())).unwrap_or(ptr::null_mut())
}

/// # Safety
/// `data` must be null (when `len == 0`) or point to `len` readable bytes.
#[no_mangle]
pub unsafe extern "C" fn personal_core_sha256_hex(data: *const u8, len: usize) -> *mut c_char {
    catch_unwind(AssertUnwindSafe(|| {
        input_slice(data, len)
            .map(|bytes| c_string(sha256_hex(bytes)))
            .unwrap_or(ptr::null_mut())
    }))
    .unwrap_or(ptr::null_mut())
}

/// # Safety
/// `password`, `salt`, and `out_key` must be valid for their respective lengths (`out_key` >= 32 bytes).
#[no_mangle]
pub unsafe extern "C" fn personal_core_derive_key(
    password: *const u8,
    password_len: usize,
    salt: *const u8,
    salt_len: usize,
    out_key: *mut u8,
) -> i32 {
    let result = catch_unwind(AssertUnwindSafe(|| {
        if out_key.is_null() {
            return -1;
        }
        let (Some(password), Some(salt)) = (input_slice(password, password_len), input_slice(salt, salt_len)) else {
            return -1;
        };
        match derive_key(password, salt) {
            Ok(mut key) => {
                std::ptr::copy_nonoverlapping(key.as_ptr(), out_key, KEY_LEN);
                zeroize_bytes(&mut key);
                0
            }
            Err(_) => -1,
        }
    }));
    result.unwrap_or(-1)
}

/// # Safety
/// `data`, `key` (32 bytes), `associated_data`, and `out_len` must be valid for their lengths.
#[no_mangle]
pub unsafe extern "C" fn personal_core_compress_encrypt(
    data: *const u8,
    data_len: usize,
    key: *const u8,
    key_len: usize,
    associated_data: *const u8,
    associated_data_len: usize,
    out_len: *mut usize,
) -> *mut u8 {
    catch_unwind(AssertUnwindSafe(|| {
        if out_len.is_null() {
            return ptr::null_mut();
        }
        let (Some(data), Some(key), Some(associated_data)) = (
            input_slice(data, data_len),
            input_slice(key, key_len),
            input_slice(associated_data, associated_data_len),
        ) else {
            return ptr::null_mut();
        };
        if key.len() != KEY_LEN {
            return ptr::null_mut();
        }
        let mut key_array = [0u8; KEY_LEN];
        key_array.copy_from_slice(key);
        let result = compress_encrypt(data, &key_array, associated_data);
        zeroize_bytes(&mut key_array);
        match result {
            Ok(blob) => boxed_bytes(blob, out_len),
            Err(_) => ptr::null_mut(),
        }
    }))
    .unwrap_or(ptr::null_mut())
}

/// # Safety
/// `data`, `key` (32 bytes), `associated_data`, and `out_len` must be valid for their lengths.
#[no_mangle]
pub unsafe extern "C" fn personal_core_decrypt_decompress(
    data: *const u8,
    data_len: usize,
    key: *const u8,
    key_len: usize,
    associated_data: *const u8,
    associated_data_len: usize,
    out_len: *mut usize,
) -> *mut u8 {
    catch_unwind(AssertUnwindSafe(|| {
        if out_len.is_null() {
            return ptr::null_mut();
        }
        let (Some(data), Some(key), Some(associated_data)) = (
            input_slice(data, data_len),
            input_slice(key, key_len),
            input_slice(associated_data, associated_data_len),
        ) else {
            return ptr::null_mut();
        };
        if key.len() != KEY_LEN {
            return ptr::null_mut();
        }
        let mut key_array = [0u8; KEY_LEN];
        key_array.copy_from_slice(key);
        let result = decrypt_decompress(data, &key_array, associated_data);
        zeroize_bytes(&mut key_array);
        match result {
            Ok(plain) => boxed_bytes(plain, out_len),
            Err(_) => ptr::null_mut(),
        }
    }))
    .unwrap_or(ptr::null_mut())
}

/// # Safety
/// `json` must be valid for `len` bytes.
#[no_mangle]
pub unsafe extern "C" fn personal_core_schedule_json(json: *const u8, len: usize) -> *mut c_char {
    catch_unwind(AssertUnwindSafe(|| {
        let Some(bytes) = input_slice(json, len) else {
            return ptr::null_mut();
        };
        let request: ScheduleRequest = match serde_json::from_slice(bytes) {
            Ok(value) => value,
            Err(_) => return ptr::null_mut(),
        };
        let result: ScheduleResult = auto_scheduler::schedule(&request.tasks, &request.blocks);
        match serde_json::to_string(&result) {
            Ok(json) => c_string(json),
            Err(_) => ptr::null_mut(),
        }
    }))
    .unwrap_or(ptr::null_mut())
}

/// # Safety
/// `data` must have been allocated by this library with `len` bytes, or be null.
#[no_mangle]
pub unsafe extern "C" fn personal_core_free_bytes(data: *mut u8, len: usize) {
    if data.is_null() {
        return;
    }
    drop(Box::from_raw(std::ptr::slice_from_raw_parts_mut(data, len)));
}

/// # Safety
/// `value` must have been allocated by `CString::into_raw`, or be null.
#[no_mangle]
pub unsafe extern "C" fn personal_core_free_string(value: *mut c_char) {
    if value.is_null() {
        return;
    }
    drop(CString::from_raw(value));
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn schedule_json_parses_and_returns_assignments() {
        let input = serde_json::json!({
            "tasks": [{ "id": "t1", "estimated_minutes": 30, "priority": 3 }],
            "blocks": [{ "id": "b1", "start_ms": 0, "end_ms": 3_600_000 }]
        })
        .to_string();
        let ptr = unsafe { personal_core_schedule_json(input.as_ptr(), input.len()) };
        assert!(!ptr.is_null());
        let json = unsafe { std::ffi::CStr::from_ptr(ptr) }.to_str().unwrap().to_string();
        unsafe { personal_core_free_string(ptr) };

        let result: ScheduleResult = serde_json::from_str(&json).unwrap();
        assert_eq!(result.assignments.len(), 1);
        assert_eq!(result.assignments[0].task_id, "t1");
        assert!(result.unassigned.is_empty());
    }

    #[test]
    fn version_is_exposed() {
        let ptr = personal_core_version();
        assert!(!ptr.is_null());
        let version = unsafe { std::ffi::CStr::from_ptr(ptr) }.to_str().unwrap().to_string();
        unsafe { personal_core_free_string(ptr) };
        assert_eq!(version, env!("CARGO_PKG_VERSION"));
    }
}
