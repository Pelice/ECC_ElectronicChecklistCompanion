// ECC sortable: HTML5 drag & drop for reordering list rows.
// Only the drag handle (.drag-handle) is draggable, so clicks on buttons/inputs
// inside the row always work. Notifies .NET via DotNetObjectReference on drop.
// Cleanups are tracked PER CONTAINER so multiple sections can be sortable at once.
window.eccSortable = {
    _cleanupsByContainer: {},

    init: function (dotNetRef, containerSelector) {
        // Cleanup previous listeners for THIS container only
        if (window.eccSortable._cleanupsByContainer[containerSelector]) {
            window.eccSortable._cleanupsByContainer[containerSelector].forEach(fn => fn());
            window.eccSortable._cleanupsByContainer[containerSelector] = [];
        }

        const container = document.querySelector(containerSelector);
        if (!container) {
            console.warn('[eccSortable] Container not found:', containerSelector);
            return;
        }

        const handles = container.querySelectorAll('.drag-handle');
        console.log('[eccSortable] Initializing', containerSelector, 'with', handles.length, 'handles');

        let draggedRow = null;
        const cleanups = [];

        const onDragStart = (e) => {
            const handle = e.currentTarget;
            draggedRow = handle.closest('.sortable-item');
            if (!draggedRow) return;
            draggedRow.classList.add('dragging');
            e.dataTransfer.effectAllowed = 'move';
            e.dataTransfer.setData('text/plain', handle.dataset.itemIndex);
        };

        const onDragEnd = (e) => {
            if (draggedRow) draggedRow.classList.remove('dragging');
            draggedRow = null;
        };

        const onDragOver = (e) => {
            e.preventDefault();
            if (!draggedRow) return;
            e.dataTransfer.dropEffect = 'move';
            const afterElement = getDragAfterElement(container, e.clientY);
            if (afterElement == null) {
                container.appendChild(draggedRow);
            } else if (afterElement !== draggedRow) {
                container.insertBefore(draggedRow, afterElement);
            }
        };

        const onDrop = (e) => {
            e.preventDefault();
            if (!draggedRow) return;
            // Read the new order of item indices from the DOM (via handles)
            const currentHandles = Array.from(container.querySelectorAll('.drag-handle'));
            const newOrder = currentHandles.map(h => parseInt(h.dataset.itemIndex, 10));
            const sectionIndex = parseInt(container.dataset.sectionIndex, 10);
            console.log('[eccSortable] Drop detected, new order:', newOrder);
            dotNetRef.invokeMethodAsync('OnItemsReordered', sectionIndex, newOrder);
        };

        function getDragAfterElement(container, y) {
            const rows = [...container.querySelectorAll('.sortable-item:not(.dragging)')];
            return rows.reduce((closest, child) => {
                const box = child.getBoundingClientRect();
                const offset = y - box.top - box.height / 2;
                if (offset < 0 && offset > closest.offset) {
                    return { offset: offset, element: child };
                }
                return closest;
            }, { offset: Number.NEGATIVE_INFINITY }).element;
        }

        handles.forEach(handle => {
            handle.addEventListener('dragstart', onDragStart);
            handle.addEventListener('dragend', onDragEnd);
            cleanups.push(() => {
                handle.removeEventListener('dragstart', onDragStart);
                handle.removeEventListener('dragend', onDragEnd);
            });
        });

        // dragover/drop on the container (once)
        container.addEventListener('dragover', onDragOver);
        container.addEventListener('drop', onDrop);
        cleanups.push(() => {
            container.removeEventListener('dragover', onDragOver);
            container.removeEventListener('drop', onDrop);
        });

        window.eccSortable._cleanupsByContainer[containerSelector] = cleanups;
    }
};
