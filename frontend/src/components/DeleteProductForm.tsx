import { deleteProduct, type Product } from '../api/products';
import { DeleteWithReasonForm } from './DeleteWithReasonForm';

interface DeleteProductFormProps {
    product: Product;
    onDeleted: () => void;
    onCancel: () => void;
}

/** Eliminar un producto desde el listado (R49F). */
export function DeleteProductForm({ product, onDeleted, onCancel }: DeleteProductFormProps) {
    return (
        <DeleteWithReasonForm
            label="Eliminar producto"
            question={`¿Eliminar «${product.productName}»? Esta acción no se puede deshacer.`}
            remove={(reason) => deleteProduct(product.productId, reason)}
            onDeleted={onDeleted}
            onCancel={onCancel}
        />
    );
}
