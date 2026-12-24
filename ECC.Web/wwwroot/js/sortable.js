// ECC sortable: HTML5 drag & drop for reordering list rows.
// Notifies .NET via DotNetObjectReference when the order changes.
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

        const rows = container.querySelectorAll('.sortable-item');
        console.log('[eccSortable] Initializing', containerSelector, 'with', rows.length, 'rows');

        let draggedRow = null;
        const cleanups = [];

        const onDragStart = (e) => {
            draggedRow = e.currentTarget;
            draggedRow.classList.add('dragging');
            e.dataTransfer.effectAllowed = 'move';
            e.dataTransfer.setData('text/plain', draggedRow.dataset.itemIndex);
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
            // Read the new order of item indices from the DOM
            const currentRows = Array.from(container.querySelectorAll('.sortable-item'));
            const newOrder = currentRows.map(r => parseInt(r.dataset.itemIndex, 10));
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

        rows.forEach(row => {
            row.addEventListener('dragstart', onDragStart);
            row.addEventListener('dragend', onDragEnd);
            row.addEventListener('dragover', onDragOver);
            row.addEventListener('drop', onDrop);
            cleanups.push(() => {
                row.removeEventListener('dragstart', onDragStart);
                row.removeEventListener('dragend', onDragEnd);
                row.removeEventListener('dragover', onDragOver);
                row.removeEventListener('drop', onDrop);
            });
        });

        window.eccSortable._cleanupsByContainer[containerSelector] = cleanups;
    }
};
