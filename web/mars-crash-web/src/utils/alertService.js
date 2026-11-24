import Swal from 'sweetalert2';

const defaultSwal = Swal.mixin({
  confirmButtonColor: '#2563eb',
  cancelButtonColor: '#6b7280',
  reverseButtons: true,
  allowOutsideClick: () => !Swal.isLoading(),
});

export const alertService = {
  /**
   * Generic confirmation popup
   * @returns {Promise<boolean>} true if user confirmed
   */
  async confirm({
    title = 'Are you sure?',
    text = 'Do you want to proceed with this action?',
    confirmText = 'Yes, continue',
    cancelText = 'Cancel',
    icon = 'question',
  } = {}) {
    const result = await defaultSwal.fire({
      title,
      text,
      icon,
      showCancelButton: true,
      confirmButtonText: confirmText,
      cancelButtonText: cancelText,
    });

    return result.isConfirmed;
  },

  /**
   * Success toast / popup
   */
  success(message = 'Saved successfully!', title = 'Success') {
    return defaultSwal.fire({
      icon: 'success',
      title,
      text: message,
      timer: 2000,
      showConfirmButton: false,
    });
  },

  /**
   * Error popup
   */
  error(message = 'Something went wrong. Please try again.', title = 'Error') {
    return defaultSwal.fire({
      icon: 'error',
      title,
      text: message,
    });
  },

  /**
   * Centralized "Confirm -> Save (with loader) -> Success/Error" flow
   */
  async confirmAndSave({
    title = 'Save changes?',
    text = 'Are you sure you want to save these changes?',
    confirmText = 'Save',
    successMessage = 'Your changes have been saved.',
    onSave, // async () => { ... }
  }) {
    const result = await defaultSwal.fire({
      title,
      text,
      icon: 'question',
      showCancelButton: true,
      confirmButtonText: confirmText,
      cancelButtonText: 'Cancel',
      showLoaderOnConfirm: true,
      preConfirm: async () => {
        try {
          return await onSave();
        } catch (err) {
          const errMsg =
            err?.response?.data?.message || err?.message || 'Failed to save.';
          Swal.showValidationMessage(errMsg);
          return false;
        }
      },
    });

    if (result.isConfirmed) {
      await this.success(successMessage);
      return { saved: true, data: result.value };
    }

    return { saved: false, data: null };
  },
};