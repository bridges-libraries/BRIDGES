using System;
using System.Collections.Generic;

using Mat = BRIDGES.Numerics.LinearAlgebra.Matrices;
using Vect = BRIDGES.Numerics.LinearAlgebra.Vectors;
using SStor = BRIDGES.Numerics.LinearAlgebra.Matrices.SparseStorages;


namespace BRIDGES.Numerics.LinearAlgebra.Matrices.Double.Factorisation
{
    /// <summary>
    /// Defines the Cholesky factorisation of a <see langword="double"/>-valued <see cref="SparseMatrix{T}"/>.
    /// </summary>
    public class SparseCholesky : Mat.Factorisation.ISparseFactorisation<double>
    {
        #region Fields

        /// <summary>
        /// Cholesky factorisation.
        /// </summary>
        private CSparse.Double.Factorization.SparseCholesky _factorisation;

        #endregion

        #region Constructors

        /// <summary>
        /// Initialises a new instance of the <see cref="SparseCholesky"/> class from its factorisation.
        /// </summary>
        /// <param name="factorisation"> The cholesky factorisation. </param>
        private SparseCholesky(CSparse.Double.Factorization.SparseCholesky factorisation)
        {
            _factorisation = factorisation;
        }

        #endregion

        #region "Static Constructors"

        /// <inheritdoc/>
        public static SparseCholesky Build(SparseMatrix<double> matrix)
        {
            if (matrix.StorageFormat is not SStor.SparseStorageFormat.CompressedColumn)
            {
                throw new NotImplementedException("This operation is currently only available for compressed column storage.");
            }

            SStor.CompressedColumn<double>? ccs = matrix.GetSparseStorage() as SStor.CompressedColumn<double>;
            CSparse.Storage.CompressedColumnStorage<double> csparse_CCS = new CSparse.Double.SparseMatrix(ccs!.RowCount, ccs!.ColumnCount, ccs!._values, ccs!._rowIndices, ccs!._columnPointers);

            CSparse.Double.Factorization.SparseCholesky cholesky = CSparse.Double.Factorization.SparseCholesky.Create(csparse_CCS, CSparse.ColumnOrdering.MinimumDegreeAtPlusA);

            return new SparseCholesky(cholesky);
        }

        #endregion

        #region Public Methods

        /// <inheritdoc/>
        public Vect.SparseVector<double> Solve(Vect.SparseVector<double> vector)
        {
            double[] x = new double[vector.RowCount];
            _factorisation.Solve(vector.ToArray(), x);

            List<int> rowIndices = new List<int>();
            List<double> values = new List<double>();
            for (int i = 0; i < x.Length; i++)
            {
                if (x[i] != 0.0) { rowIndices.Add(i); values.Add(x[i]); }
            }

            return new Vect.SparseVector<double>(x.Length, rowIndices, values);
        }

        /// <inheritdoc/>
        public Vect.DenseVector<double> Solve(Vect.DenseVector<double> vector)
        {
            double[] x = new double[vector.RowCount];
            _factorisation.Solve(vector._components, x);

            return new Vect.DenseVector<double>(x);
        }

        #endregion


        #region Explicit : Mat.Factorisation.ISparseFactorisation<double>

        /// <inheritdoc/>
        static Mat.Factorisation.ISparseFactorisation<double> Mat.Factorisation.ISparseFactorisation<double>.Build(SparseMatrix<double> matrix)
        {
            return Build(matrix);
        }

        #endregion

    }
}
