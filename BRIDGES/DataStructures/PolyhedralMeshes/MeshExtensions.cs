using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Euc3D = BRIDGES.Geometry.Euclidean3D;
using Mat = BRIDGES.Numerics.LinearAlgebra.Matrices;
using System.Transactions;
using System.Collections.Concurrent;


namespace BRIDGES.DataStructures.PolyhedralMeshes
{
    /// <summary>
    /// Class containing extension methods for the <see cref="Mesh{TVertexTraits, TEdgeTraits, TFaceTraits}"/> data-structure.
    /// </summary>
    public static partial class MeshExtensions
    {
        #region VTraits : IPositionTrait;

        /// <summary>
        /// Creates the vertex-wise influence area matrix of the triangular mesh. 
        /// </summary>
        /// <remarks> It corresponds to the diagonal matrix where each vertex is assigned with its tributary area (using the <see cref="Euc3D.VertexAreaType.VoronoiCell"/>).</remarks>
        /// <returns> The [V x V] diagonal matrix, where V is the vertex count. </returns>
        public static Mat.SparseMatrix<double> InfluenceAreaMatrix<VTraits,ETraits,FTraits>(this Mesh<VTraits,ETraits,FTraits> mesh)
            where VTraits : VertexTraits.IPositionTrait
        {
            // The mesh is assumed clean (in particular, the indexing is consecutive).

            int[] columnPointers = new int[mesh.VertexCount + 1];
            int[] rowIndices = new int[mesh.VertexCount];
            double[] values = new double[mesh.VertexCount];
            Parallel.ForEach(mesh.GetVertices(), vertex =>
            {
                columnPointers[vertex.Index] = vertex.Index;
                rowIndices[vertex.Index] = vertex.Index;
                values[vertex.Index] = vertex.InfluenceArea(Euc3D.VertexAreaType.VoronoiCell);
                //Même remarque que précédemment, on peut peut-être aller plus vite en itérant sur les faces, ce qui 
                //implique de devoir écrire plusieurs fois sur la liste correspondant aux sommets, ça n'est pas forcément idéal...
            });
            columnPointers[mesh.VertexCount] = mesh.VertexCount;

            Mat.SparseStorages.CompressedColumn<double> ccs = new Mat.SparseStorages.CompressedColumn<double>(values.Length, values.Length, columnPointers, rowIndices, values);
            return new Mat.SparseMatrix<double>(ccs);
        }


        //  ----    ----    Private    ----    ----  //

        /// <summary>
        /// Creates the diagonal matrix whose components are the inversed area of each face, repeated three consectutive times.
        /// </summary>
        /// <param name="mesh"> Mesh to operate from. </param>
        /// <returns> The [3F x 3F] diagonnal matrix, where F is face count. </returns>
        private static Mat.SparseMatrix<double> TripleInverseAreaMatrix<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits> mesh)
            where VTraits : VertexTraits.IPositionTrait
        {
            // The mesh is assumed clean (in particular, the indexing is consecutive).

            int[] columnPointers = new int[3 * mesh.FaceCount + 1];
            int[] rowIndices = new int[3 * mesh.FaceCount];
            double[] values = new double[3 * mesh.FaceCount];
            Parallel.ForEach(mesh.GetFaces(), face =>
            {
                double inverseArea = 1.0 / face.Area();

                columnPointers[3 * face.Index] = 3 * face.Index;
                rowIndices[3 * face.Index] = 3 * face.Index;
                values[3 * face.Index] = inverseArea;

                columnPointers[3 * face.Index + 1] = 3 * face.Index + 1;
                rowIndices[3 * face.Index + 1] = 3 * face.Index + 1;
                values[3 * face.Index + 1] = inverseArea;

                columnPointers[3 * face.Index + 2] = 3 * face.Index + 2;
                rowIndices[3 * face.Index + 2] = 3 * face.Index + 2;
                values[3 * face.Index + 2] = inverseArea;
            });
            columnPointers[3 * mesh.FaceCount] = 3 * mesh.FaceCount;

            Mat.SparseStorages.CompressedColumn<double> ccs = new Mat.SparseStorages.CompressedColumn<double>(3 * mesh.FaceCount, 3 * mesh.FaceCount, columnPointers, rowIndices, values);
            return new Mat.SparseMatrix<double>(ccs);
        }

        #endregion

        #region VTraits : IPositionTrait; FTraits : ITriangularTrait

        /// <summary>
        /// Creates the gradient matrix <c>G</c> associated with the mesh. 
        /// </summary>
        /// <remarks> The face-wise gradient of a vertex-based scalar field <c>U</c> is obtained by performing the product : <c>G*U</c>. </remarks>
        /// <param name="mesh"> The mesh to operate from. </param>
        /// <returns> The [3F x V] gradient matrix, where F is the face count and V the vertex count. </returns>
        public static Mat.SparseMatrix<double> GradientMatrix<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits> mesh)
            where VTraits : VertexTraits.IPositionTrait
            where FTraits : FaceTraits.ITriangularTrait
        {

            Mat.SparseMatrix<double> tripleInverseArea = mesh.TripleInverseAreaMatrix();
            Mat.SparseMatrix<double> faceEdgeRotation = mesh.FaceEdgeRotationMatrix();

            return (0.5 * tripleInverseArea) * faceEdgeRotation;
        }

        /// <summary>
        /// Creates the divergence matrix D associated with a mesh.
        /// </summary>
        /// <remarks> The vertex-wise gradient of a face-based vector field <c>X</c> is obtained by performing the product : <c>D*X</c>. </remarks>
        /// <param name="mesh"> The mesh to operate from. </param>
        /// <returns>  The [V x 3F] gradient matrix, where V is the vertex count and F the face count. </returns>
        public static Mat.SparseMatrix<double> DivergenceMatrix<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits> mesh)
            where VTraits : VertexTraits.IPositionTrait
            where FTraits : FaceTraits.ITriangularTrait
        {
            int rowCount = mesh.VertexCount;
            int columnCount = 3 * mesh.FaceCount;

            int[] columnPointers = new int[columnCount + 1];
            int[] rowIndices = new int[9 * mesh.FaceCount];
            double[] values = new double[9 * mesh.FaceCount];
            
            int[] order = new int[3];
            Euc3D.Vector[] vertexWeightVectors = new Euc3D.Vector[3];
            for (int i_F = 0; i_F < mesh.FaceCount; i_F++)
            {
                IReadOnlyList<Mesh<VTraits, ETraits, FTraits>.Vertex> faceVertices = mesh.GetFace(i_F).FaceVertices();

                for (int i_FV = 0; i_FV < 3; i_FV++)
                {
                    Euc3D.Point p_a = faceVertices[i_FV].Traits.Position;
                    Euc3D.Point p_b = faceVertices[(i_FV + 1) % 3].Traits.Position;
                    Euc3D.Point p_c = faceVertices[(i_FV + 2) % 3].Traits.Position;

                    Euc3D.Vector e_ab = new Euc3D.Vector(p_a, p_b);
                    Euc3D.Vector e_ac = new Euc3D.Vector(p_a, p_c);

                    double cotan_b = Euc3D.Polygon.Cotan(p_b, p_a, p_c);
                    double cotan_c = Euc3D.Polygon.Cotan(p_c, p_a, p_b);

                    vertexWeightVectors[i_FV] = 0.5 * (cotan_c * e_ab + cotan_b * e_ac);
                }

                // Sort the face vertices according to their index to fill the columns properly
                order[0] = 0; order[1] = 1; order[2] = 2;
                if (faceVertices[order[0]].Index > faceVertices[order[1]].Index) {  int tmp = order[0]; order[0] = order[1]; order[1] = tmp; }
                if (faceVertices[order[1]].Index > faceVertices[order[2]].Index) { int tmp = order[1]; order[1] = order[2]; order[2] = tmp; }
                if (faceVertices[order[0]].Index > faceVertices[order[1]].Index) { int tmp = order[0]; order[0] = order[1]; order[1] = tmp; }

                for (int i_Coord = 0; i_Coord < 3; i_Coord++)
                {
                    int i_Column = (3 * i_F) + i_Coord;
                    int index = (9 * i_F) + (3 * i_Coord);

                    columnPointers[i_Column] = index;
                    for (int i_SFV = 0; i_SFV < 3; i_SFV++)
                    {
                        rowIndices[index + i_SFV] = faceVertices[order[i_SFV]].Index;
                        values[index + i_SFV] = vertexWeightVectors[order[i_SFV]][i_Coord];
                    }
                }
            }
            columnPointers[columnCount] = 9 * mesh.FaceCount;

            Mat.SparseStorages.CompressedColumn<double> ccs = new Mat.SparseStorages.CompressedColumn<double>(rowCount, columnCount, columnPointers, rowIndices, values);
            return new Mat.SparseMatrix<double>(ccs);
        }


        //  ----    ----    Private    ----    ----  //

        /// <summary>
        /// Creates the matrix mapping the vertex-based scalar values to the face-wise gradients.
        /// </summary>
        /// <remarks> The component (i,j) contains the edge opposite to vertex i in face j, rotated by 90° about the face unit normal. </remarks>
        /// <param name="mesh"> The triangular mesh to operate from. </param>
        /// <returns> The [3F x V] matrix, where F is the face count and V the vertex count. </returns>
        private static Mat.SparseMatrix<double> FaceEdgeRotationMatrix<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits> mesh)
            where VTraits : VertexTraits.IPositionTrait
            where FTraits : FaceTraits.ITriangularTrait
        {
            List<int> columnPointers = new List<int>();
            List<int> rowIndices = new List<int>();
            List<double> values = new List<double>();

            int totalPointer = 0;
            columnPointers.Add(totalPointer);

            for (int i = 0; i < mesh.VertexCount; i++)
            {
                Mesh<VTraits, ETraits, FTraits>.Vertex vertex = mesh.GetVertex(i);

                List<Mesh<VTraits, ETraits, FTraits>.Face> adjacentFaces = new List<Mesh<VTraits, ETraits, FTraits>.Face>(vertex.AdjacentFaces());
                // Faces are sorted according to there index to fill the columns in order
                adjacentFaces.Sort((adjFaceA, adjFaceB) => adjFaceA.Index.CompareTo(adjFaceB.Index));

                for (int j = 0; j < adjacentFaces.Count; j++)
                {
                    IReadOnlyList<Mesh<VTraits, ETraits, FTraits>.Vertex> faceVertices = adjacentFaces[j].FaceVertices();

                    // i_V1 is the (local) index in the list of face vertices, of the considered vertex 
                    int i_V1, i_V2, i_V3;
                    if (faceVertices[0].Equals(vertex)) { i_V1 = 0; i_V2 = 1; i_V3 = 2; }
                    else if (faceVertices[1].Equals(vertex)) { i_V1 = 1; i_V2 = 2; i_V3 = 0; }
                    else { i_V1 = 2; i_V2 = 0; i_V3 = 1; }

                    // e1 is the direction of the (half)edge opposite to the considered vertex in the face
                    Euc3D.Vector e1 = new Euc3D.Vector(faceVertices[i_V2].Traits.Position, faceVertices[i_V3].Traits.Position);
                    Euc3D.Vector e2 = new Euc3D.Vector(faceVertices[i_V3].Traits.Position, faceVertices[i_V1].Traits.Position);
                    Euc3D.Vector n = Euc3D.Vector.CrossProduct(e1, e2); n.Unitise();

                    Euc3D.Vector x = Euc3D.Vector.CrossProduct(n, e1);

                    values.Add(x.X);
                    values.Add(x.Y);
                    values.Add(x.Z);
                    rowIndices.Add(3 * adjacentFaces[j].Index);
                    rowIndices.Add(3 * adjacentFaces[j].Index + 1);
                    rowIndices.Add(3 * adjacentFaces[j].Index + 2);

                    totalPointer += 3;
                }
                columnPointers.Add(totalPointer);
            }

            Mat.SparseStorages.CompressedColumn<double> ccs = new Mat.SparseStorages.CompressedColumn<double>(3 * mesh.FaceCount, mesh.VertexCount, columnPointers.ToArray(), rowIndices.ToArray(), values.ToArray());
            return new Mat.SparseMatrix<double>(ccs);
        }
        
        #endregion
    }
}
