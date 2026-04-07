// Please see Scripts section in _Layout.cshtml for global JavaScript functions

// Common utility functions
function showToast(message, type = 'info') {
    const toastContainer = getOrCreateToastContainer();
    const toastId = 'toast-' + Date.now();
    
    const toast = `
        <div id="${toastId}" class="toast align-items-center text-white bg-${type} border-0" role="alert" aria-live="assertive" aria-atomic="true">
            <div class="d-flex">
                <div class="toast-body">
                    ${message}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
            </div>
        </div>
    `;
    
    toastContainer.append(toast);
    
    const toastElement = new bootstrap.Toast(document.getElementById(toastId));
    toastElement.show();
    
    // Remove toast element after it's hidden
    document.getElementById(toastId).addEventListener('hidden.bs.toast', function() {
        this.remove();
    });
}

function getOrCreateToastContainer() {
    let container = $('#toast-container');
    if (container.length === 0) {
        container = $('<div id="toast-container" class="toast-container position-fixed top-0 end-0 p-3" style="z-index: 1055;"></div>');
        $('body').append(container);
    }
    return container;
}

// Loading overlay functions
function showLoadingOverlay(message = 'Loading...') {
    const overlay = `
        <div id="loading-overlay" class="position-fixed top-0 start-0 w-100 h-100 d-flex align-items-center justify-content-center" 
             style="background-color: rgba(0,0,0,0.5); z-index: 9999;">
            <div class="text-center text-white">
                <div class="spinner-border mb-3" role="status">
                    <span class="visually-hidden">Loading...</span>
                </div>
                <div>${message}</div>
            </div>
        </div>
    `;
    
    $('body').append(overlay);
}

function hideLoadingOverlay() {
    $('#loading-overlay').remove();
}

// Form validation helpers
function validateEmail(email) {
    const re = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return re.test(email);
}

function validateRequired(value) {
    return value && value.trim().length > 0;
}

function validateMinLength(value, minLength) {
    return value && value.trim().length >= minLength;
}

function validateMaxLength(value, maxLength) {
    return !value || value.trim().length <= maxLength;
}

function validateDate(dateString) {
    const date = new Date(dateString);
    return date instanceof Date && !isNaN(date);
}

function validateFutureDate(dateString) {
    const date = new Date(dateString);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return date >= today;
}

// Error handling
function handleApiError(xhr, defaultMessage = 'An error occurred') {
    let errorMessage = defaultMessage;
    
    if (xhr.responseJSON) {
        if (xhr.responseJSON.message) {
            errorMessage = xhr.responseJSON.message;
        } else if (xhr.responseJSON.errors) {
            // Handle validation errors
            const errors = xhr.responseJSON.errors;
            const errorMessages = [];
            
            for (const field in errors) {
                if (errors[field] && Array.isArray(errors[field])) {
                    errorMessages.push(...errors[field]);
                }
            }
            
            if (errorMessages.length > 0) {
                errorMessage = errorMessages.join(', ');
            }
        }
    } else if (xhr.responseText) {
        try {
            const response = JSON.parse(xhr.responseText);
            if (response.message) {
                errorMessage = response.message;
            }
        } catch (e) {
            // If parsing fails, use the response text if it's short enough
            if (xhr.responseText.length < 200) {
                errorMessage = xhr.responseText;
            }
        }
    }
    
    // Handle specific HTTP status codes
    switch (xhr.status) {
        case 401:
            errorMessage = 'You are not authorized. Please log in again.';
            // Redirect to login if token is invalid
            setTimeout(() => {
                logout();
            }, 2000);
            break;
        case 403:
            errorMessage = 'You do not have permission to perform this action.';
            break;
        case 404:
            errorMessage = 'The requested resource was not found.';
            break;
        case 500:
            errorMessage = 'A server error occurred. Please try again later.';
            break;
    }
    
    return errorMessage;
}

// Local storage helpers
function setLocalStorage(key, value) {
    try {
        localStorage.setItem(key, JSON.stringify(value));
        return true;
    } catch (e) {
        console.error('Failed to save to localStorage:', e);
        return false;
    }
}

function getLocalStorage(key, defaultValue = null) {
    try {
        const item = localStorage.getItem(key);
        return item ? JSON.parse(item) : defaultValue;
    } catch (e) {
        console.error('Failed to read from localStorage:', e);
        return defaultValue;
    }
}

function removeLocalStorage(key) {
    try {
        localStorage.removeItem(key);
        return true;
    } catch (e) {
        console.error('Failed to remove from localStorage:', e);
        return false;
    }
}

// Date formatting helpers
function formatDateTime(dateString, includeTime = false) {
    const date = new Date(dateString);
    const options = {
        year: 'numeric',
        month: 'short',
        day: 'numeric'
    };
    
    if (includeTime) {
        options.hour = '2-digit';
        options.minute = '2-digit';
    }
    
    return date.toLocaleDateString('en-US', options);
}

function formatRelativeTime(dateString) {
    const date = new Date(dateString);
    const now = new Date();
    const diffMs = now - date;
    const diffSecs = Math.floor(diffMs / 1000);
    const diffMins = Math.floor(diffSecs / 60);
    const diffHours = Math.floor(diffMins / 60);
    const diffDays = Math.floor(diffHours / 24);
    
    if (diffSecs < 60) return 'Just now';
    if (diffMins < 60) return `${diffMins}m ago`;
    if (diffHours < 24) return `${diffHours}h ago`;
    if (diffDays < 7) return `${diffDays}d ago`;
    
    return formatDateTime(dateString);
}

// Table helpers
function initializeDataTable(tableId, options = {}) {
    const defaultOptions = {
        responsive: true,
        pageLength: 10,
        lengthMenu: [[10, 25, 50, 100], [10, 25, 50, 100]],
        language: {
            search: "Search:",
            lengthMenu: "Show _MENU_ entries",
            info: "Showing _START_ to _END_ of _TOTAL_ entries",
            infoEmpty: "No entries available",
            infoFiltered: "(filtered from _MAX_ total entries)",
            paginate: {
                first: "First",
                last: "Last",
                next: "Next",
                previous: "Previous"
            }
        }
    };
    
    const mergedOptions = { ...defaultOptions, ...options };
    return $(tableId).DataTable(mergedOptions);
}

// Modal helpers
function showConfirmModal(title, message, onConfirm, onCancel = null) {
    const modalId = 'confirm-modal-' + Date.now();
    const modal = `
        <div class="modal fade" id="${modalId}" tabindex="-1" aria-hidden="true">
            <div class="modal-dialog">
                <div class="modal-content">
                    <div class="modal-header">
                        <h5 class="modal-title">${title}</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                    </div>
                    <div class="modal-body">
                        ${message}
                    </div>
                    <div class="modal-footer">
                        <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                        <button type="button" class="btn btn-primary" id="${modalId}-confirm">Confirm</button>
                    </div>
                </div>
            </div>
        </div>
    `;
    
    $('body').append(modal);
    
    const modalElement = new bootstrap.Modal(document.getElementById(modalId));
    
    // Handle confirm button click
    $(`#${modalId}-confirm`).on('click', function() {
        modalElement.hide();
        if (onConfirm) onConfirm();
    });
    
    // Handle modal hidden event
    document.getElementById(modalId).addEventListener('hidden.bs.modal', function() {
        this.remove();
        if (onCancel) onCancel();
    });
    
    modalElement.show();
}

// File upload helpers
function validateFileSize(file, maxSizeMB) {
    const maxSizeBytes = maxSizeMB * 1024 * 1024;
    return file.size <= maxSizeBytes;
}

function validateFileType(file, allowedTypes) {
    return allowedTypes.includes(file.type);
}

function formatFileSize(bytes) {
    if (bytes === 0) return '0 Bytes';
    
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
}

// URL helpers
function getQueryParam(param) {
    const urlParams = new URLSearchParams(window.location.search);
    return urlParams.get(param);
}

function updateQueryParam(param, value) {
    const url = new URL(window.location);
    url.searchParams.set(param, value);
    window.history.replaceState({}, '', url);
}

function removeQueryParam(param) {
    const url = new URL(window.location);
    url.searchParams.delete(param);
    window.history.replaceState({}, '', url);
}

// Debounce function for search inputs
function debounce(func, wait, immediate) {
    let timeout;
    return function executedFunction() {
        const context = this;
        const args = arguments;
        
        const later = function() {
            timeout = null;
            if (!immediate) func.apply(context, args);
        };
        
        const callNow = immediate && !timeout;
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
        
        if (callNow) func.apply(context, args);
    };
}

// Initialize common functionality when document is ready
$(document).ready(function() {
    // Initialize tooltips
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function(tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
    
    // Initialize popovers
    const popoverTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="popover"]'));
    popoverTriggerList.map(function(popoverTriggerEl) {
        return new bootstrap.Popover(popoverTriggerEl);
    });
    
    // Auto-hide alerts after 5 seconds
    setTimeout(function() {
        $('.alert:not(.alert-permanent)').fadeOut();
    }, 5000);
    
    // Add loading state to buttons with data-loading attribute
    $('[data-loading]').on('click', function() {
        const btn = $(this);
        const loadingText = btn.data('loading');
        const originalText = btn.html();
        
        btn.data('original-text', originalText);
        btn.html(loadingText).prop('disabled', true);
        
        // Re-enable after 10 seconds as fallback
        setTimeout(function() {
            btn.html(originalText).prop('disabled', false);
        }, 10000);
    });
});

// Export functions for use in other scripts
window.NoDuesSystem = {
    showToast,
    showLoadingOverlay,
    hideLoadingOverlay,
    validateEmail,
    validateRequired,
    validateMinLength,
    validateMaxLength,
    validateDate,
    validateFutureDate,
    handleApiError,
    setLocalStorage,
    getLocalStorage,
    removeLocalStorage,
    formatDateTime,
    formatRelativeTime,
    initializeDataTable,
    showConfirmModal,
    validateFileSize,
    validateFileType,
    formatFileSize,
    getQueryParam,
    updateQueryParam,
    removeQueryParam,
    debounce
};
